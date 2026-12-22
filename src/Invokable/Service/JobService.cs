using Invokable.Configuration;
using Invokable.Configuration.Module;
using Invokable.Factory;
using Invokable.Storages;
using Invokable.Storages.Records;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Service;

/// <summary>Creates runtime jobs and delegates their execution to the configured task service.</summary>
/// <remarks>The service rejects duplicate job identifiers within its lifetime.</remarks>
public sealed class JobService : IJobService
{
    private readonly ConcurrentDictionary<string, IJob> _jobs = new ConcurrentDictionary<string, IJob>();
    private readonly ILogger<JobService> logger;
    private readonly IJobFactory jobFactory;
    private readonly IJobTaskService jobTaskService;
    private readonly IJobFeatureStore? featureStore;
    private readonly IJobDefinitionStore? definitionStore;
    private readonly IInvokableModuleManager? moduleManager;
    private readonly IServiceProvider? serviceProvider;

    /// <summary>Creates a job service.</summary>
    /// <param name="logger">The logger used for job-service diagnostics.</param>
    /// <param name="jobFactory">Creates runtime jobs from descriptions.</param>
    /// <param name="jobTaskService">Executes created jobs.</param>
    /// <param name="featureStore">Optional store persisting the job features of every registered job.</param>
    /// <param name="definitionStore">Optional store persisting the operational definition state of every registered job.</param>
    /// <param name="moduleManager">Optional module manager whose modules configure every registered job after the startup completed.</param>
    /// <param name="serviceProvider">The application service provider handed to the module callbacks.</param>
    public JobService(ILogger<JobService> logger, IJobFactory jobFactory, IJobTaskService jobTaskService, IJobFeatureStore? featureStore = null, IJobDefinitionStore? definitionStore = null, IInvokableModuleManager? moduleManager = null, IServiceProvider? serviceProvider = null)
    {
        this.logger = logger;
        this.jobFactory = jobFactory;
        this.jobTaskService = jobTaskService;
        this.featureStore = featureStore;
        this.definitionStore = definitionStore;
        this.moduleManager = moduleManager;
        this.serviceProvider = serviceProvider;
    }

    /// <inheritdoc />
    /// <param name="jobDescription">The description from which the runtime job is created.</param>
    /// <returns>The newly registered job.</returns>
    public IJob Add(JobDescription jobDescription)
    {
        if (_jobs.ContainsKey(jobDescription.Id))
        {
            throw new InvalidOperationException($"A job with the ID '{jobDescription.Id}' already exists.");
        }

        var job = jobFactory.CreateJob(jobDescription);

        if (!_jobs.TryAdd(jobDescription.Id, job))
        {
            throw new InvalidOperationException($"A job with the ID '{jobDescription.Id}' already exists.");
        }

        if (Started)
        {
            InvokeConfigureJob(job);
        }

        return job;
    }

    /// <summary>Gets a value indicating whether the startup pipeline completed; jobs registered afterwards are handed to the module callbacks.</summary>
    internal bool Started { get; private set; }

    /// <summary>Marks the startup pipeline as complete; jobs registered from now on are handed to the module callbacks.</summary>
    internal void MarkStarted() => Started = true;

    /// <summary>Hands a job to the ConfigureJob callback of every registered module; a failing module does not fail the registration.</summary>
    private void InvokeConfigureJob(IJob job)
    {
        if (moduleManager is null || serviceProvider is null)
        {
            return;
        }

        foreach (var module in moduleManager.Modules)
        {
            try
            {
                module.ConfigureJob(serviceProvider, job);
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "The module {Module} failed to configure the job {JobId}.", module.Name, job.Id);
            }
        }
    }

    /// <inheritdoc />
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <returns>The registered job.</returns>
    /// <exception cref="JobNotFoundException">Thrown when no job with the identifier is registered.</exception>
    public IJob Read(string jobId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobId);

        if (!_jobs.TryGetValue(jobId, out var job))
        {
            throw new JobNotFoundException(jobId);
        }

        return job;
    }

    /// <inheritdoc />
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <returns>The registered job, or <see langword="null"/> when no job with the identifier is registered.</returns>
    public IJob? Find(string jobId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobId);

        return _jobs.TryGetValue(jobId, out var job) ? job : null;
    }

    /// <inheritdoc />
    /// <returns>A snapshot of all registered jobs.</returns>
    public IReadOnlyCollection<IJob> ReadAll()
    {
        return _jobs.Values.ToArray();
    }

    /// <inheritdoc />
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <returns><see langword="true"/> when the job was registered and has been removed.</returns>
    public bool Remove(string jobId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobId);

        return _jobs.TryRemove(jobId, out _);
    }
    /// <inheritdoc />
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <param name="enabled">Whether the job accepts executions.</param>
    /// <returns>The updated job, or <see langword="null"/> when the job is not registered or does not expose a mutable enabled state.</returns>
    public IJob? SetEnabled(string jobId, bool enabled)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobId);

        if (!_jobs.TryGetValue(jobId, out var job))
        {
            return null;
        }

        if (job is not Job runtimeJob)
        {
            logger.LogWarning("The job {JobId} does not expose a mutable enabled state.", jobId);
            return null;
        }

        runtimeJob.Enabled = enabled;
        logger.LogInformation("The job {JobId} is now {State}.", jobId, enabled ? "enabled" : "disabled");
        PersistDefinition(runtimeJob);
        return runtimeJob;
    }

    /// <inheritdoc />
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <param name="name">The new display name of the job.</param>
    /// <returns>The updated job, or <see langword="null"/> when the job is not registered or does not expose a mutable state.</returns>
    public IJob? Rename(string jobId, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        if (!_jobs.TryGetValue(jobId, out var job))
        {
            return null;
        }

        if (job is not Job runtimeJob)
        {
            logger.LogWarning("The job {JobId} does not expose a mutable name.", jobId);
            return null;
        }

        runtimeJob.Name = name;
        logger.LogInformation("The job {JobId} is now named {Name}.", jobId, name);
        PersistDefinition(runtimeJob);
        return runtimeJob;
    }

    /// <inheritdoc />
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <param name="maxConcurrency">The maximum number of parallel executions, or <see langword="null"/> for unlimited executions.</param>
    /// <returns>The updated job, or <see langword="null"/> when the job is not registered or does not expose a mutable state.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the limit is below 1.</exception>
    public IJob? SetMaxConcurrency(string jobId, int? maxConcurrency)
    {
        if (maxConcurrency.HasValue && maxConcurrency.Value < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maxConcurrency), maxConcurrency.Value, "The concurrency limit must be at least 1.");
        }

        if (!_jobs.TryGetValue(jobId, out var job))
        {
            return null;
        }

        if (job is not Job runtimeJob)
        {
            logger.LogWarning("The job {JobId} does not expose a mutable concurrency limit.", jobId);
            return null;
        }

        runtimeJob.MaxConcurrency = maxConcurrency;
        logger.LogInformation("The job {JobId} admits {Limit} parallel execution(s).", jobId, maxConcurrency.HasValue ? maxConcurrency.Value.ToString() : "unlimited");
        PersistDefinition(runtimeJob);
        return runtimeJob;
    }

    /// <inheritdoc />
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <param name="maxQueueDepth">The maximum number of waiting executions, <c>0</c> for an unbounded queue, or <see langword="null"/> for no queue.</param>
    /// <returns>The updated job, or <see langword="null"/> when the job is not registered or does not expose a mutable state.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the depth is below 0.</exception>
    public IJob? SetMaxQueueDepth(string jobId, int? maxQueueDepth)
    {
        if (maxQueueDepth.HasValue && maxQueueDepth.Value < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxQueueDepth), maxQueueDepth.Value, "The queue depth must not be negative.");
        }

        if (!_jobs.TryGetValue(jobId, out var job))
        {
            return null;
        }

        if (job is not Job runtimeJob)
        {
            logger.LogWarning("The job {JobId} does not expose a mutable queue depth.", jobId);
            return null;
        }

        runtimeJob.MaxQueueDepth = maxQueueDepth;
        logger.LogInformation("The job {JobId} queues {Depth} execution(s).", jobId, maxQueueDepth.HasValue ? (maxQueueDepth.Value == 0 ? "unbounded" : maxQueueDepth.Value.ToString()) : "none");
        PersistDefinition(runtimeJob);
        return runtimeJob;
    }

    /// <summary>Persists the operational definition state of a job; a failing store does not fail the operation.</summary>
    private void PersistDefinition(Job job)
    {
        if (definitionStore is null)
        {
            return;
        }

        try
        {
            definitionStore.UpsertAsync(new JobDefinitionRecord(job.Id, job.Name, job.Enabled, null, job.MaxConcurrency, job.MaxQueueDepth)).GetAwaiter().GetResult();
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Persisting the definition state of the job {JobId} failed.", job.Id);
        }
    }

    /// <inheritdoc />
    /// <param name="jobId">The stable identifier of the job; the display name follows it until it is customized.</param>
    /// <param name="targetDelegate">The delegate whose target object and method define the job.</param>
    /// <param name="configure">Optional job-description configuration.</param>
    /// <returns>The newly registered job.</returns>
    public IJob Add(string jobId, Delegate targetDelegate, Action<IJobDescriptionBuilder>? configure = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobId);

        var targetObject = targetDelegate.Target;
        var targetMethod = targetDelegate.Method;
        var jobDescription = new JobDescription(jobId, targetObject, targetMethod);

        configure?.Invoke(new JobDescriptionBuilder(jobDescription));
        return Add(jobDescription);
    }

    /// <inheritdoc />
    /// <param name="jobId">The stable identifier of the job; the display name follows it until it is customized.</param>
    /// <typeparam name="T">The target-object type referenced by the expression.</typeparam>
    /// <param name="targetDelegate">Selects the method to invoke without executing it.</param>
    /// <param name="configure">Optional job-description configuration.</param>
    /// <returns>The newly registered job.</returns>
    public IJob Add<T>(string jobId, Expression<Func<T, Delegate>> targetDelegate, Action<IJobDescriptionBuilder>? configure = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobId);

        var targetMethod = ResolveMethodCall(targetDelegate) ?? throw new InvalidOperationException("Could not resolve method from expression.");
        var jobDescription = new JobDescription(jobId, null, targetMethod);

        configure?.Invoke(new JobDescriptionBuilder(jobDescription));
        return Add(jobDescription);
    }

    /// <inheritdoc />
    /// <param name="job">The job to execute.</param>
    /// <param name="arguments">Optional argument values for target-method parameters, keyed by parameter name.</param>
    /// <returns>The completed execution task.</returns>
    public IJobTask Execute(IJob job, IReadOnlyDictionary<string, object?>? arguments = null)
    {
        return jobTaskService.Execute(job, arguments);
    }

    /// <inheritdoc />
    /// <param name="job">The job to execute.</param>
    /// <param name="cancellationToken">A token that can cancel execution.</param>
    /// <param name="arguments">Optional argument values for target-method parameters, keyed by parameter name.</param>
    /// <returns>A task producing the final job task.</returns>
    public Task<IJobTask> ExecuteAsync(IJob job, CancellationToken cancellationToken = default, IReadOnlyDictionary<string, object?>? arguments = null)
    {
        return jobTaskService.ExecuteAsync(job, cancellationToken, arguments);
    }

    private static MethodInfo? ResolveMethodCall(Expression expression)
    {
        var currentExpression = expression;

        while (true)
        {
            // Der TExecutionCondition#-Compiler verpackt Lambda-Ausdrücke in ein LambdaExpression.
            if (currentExpression is LambdaExpression lambdaExpression)
            {
                // Wir sind am Funktionskörper interessiert.
                currentExpression = lambdaExpression.Body;
                continue;
            }

            // Der Compiler kann die Delegaterstellung in einem UnaryExpression verpacken.
            if (currentExpression is UnaryExpression unaryExpression)
            {
                // Der Operand wird als der Delegaterstellungsaufruf erwartet.
                currentExpression = unaryExpression.Operand;
                continue;
            }

            // Wenn wir auf einen MethodCallExpression stoßen, untersuchen wir dessen Objekt, das eine Konstante enthalten kann, die die MethodInfo enthält.
            if (currentExpression is MethodCallExpression methodCallExpression)
            {
                // Das Objekt wird als ein ConstantExpression erwartet, dessen Wert eine MethodInfo ist.
                currentExpression = methodCallExpression.Object;
            }

            // Wenn wir ein ConstantExpression haben, das eine MethodInfo enthält, können wir es zurückgeben.
            if (currentExpression is ConstantExpression constantExpression && constantExpression.Value is MethodInfo method)
            {
                return method;
            }

            return null;
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<JobDefinitionInfo>> ReadOrphanedDefinitionsAsync(CancellationToken cancellationToken = default)
    {
        if (definitionStore is null)
        {
            return Array.Empty<JobDefinitionInfo>();
        }

        var records = await definitionStore.ReadAllAsync(cancellationToken);
        return records
            .Where(record => Find(record.JobId) is null)
            .Select(record => new JobDefinitionInfo(record.JobId, record.Name, record.Enabled, record.LastSeenAt, record.MaxConcurrency, record.MaxQueueDepth))
            .ToArray();
    }

    /// <inheritdoc />
    public async Task<JobDefinitionRemoval> RemoveOrphanedDefinitionAsync(string jobId, CancellationToken cancellationToken = default)
    {
        if (definitionStore is null)
        {
            return JobDefinitionRemoval.NotFound;
        }

        var records = await definitionStore.ReadAllAsync(cancellationToken);
        var record = records.FirstOrDefault(candidate => string.Equals(candidate.JobId, jobId, StringComparison.Ordinal));
        if (record is null)
        {
            return JobDefinitionRemoval.NotFound;
        }

        if (Find(jobId) is not null)
        {
            return JobDefinitionRemoval.StillRegistered;
        }

        await definitionStore.RemoveAsync(jobId, cancellationToken);
        return JobDefinitionRemoval.Removed;
    }
}

