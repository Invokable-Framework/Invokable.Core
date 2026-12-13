using Invokable.Configuration;
using Invokable.Exceptions;
using Invokable.Factory;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Text;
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

    /// <summary>Creates a job service.</summary>
    /// <param name="logger">The logger used for job-service diagnostics.</param>
    /// <param name="jobFactory">Creates runtime jobs from descriptions.</param>
    /// <param name="jobTaskService">Executes created jobs.</param>
    public JobService(ILogger<JobService> logger, IJobFactory jobFactory, IJobTaskService jobTaskService)
    {
        this.logger = logger;
        this.jobFactory = jobFactory;
        this.jobTaskService = jobTaskService;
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

        return job;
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
    /// <typeparam name="T">The target-object type used by the selector.</typeparam>
    /// <param name="targetDelegate">Selects the method to invoke without executing it.</param>
    /// <param name="configure">Optional job-description configuration.</param>
    /// <returns>The newly registered job.</returns>
    public IJob Add<T>(Func<T, Delegate> targetDelegate, Action<IJobDescriptionBuilder>? configure = null)
    {
        var targetMethod = targetDelegate.Method;
        var jobDescription = new JobDescription(Guid.NewGuid().ToString(), null, targetMethod);

        configure?.Invoke(new JobDescriptionBuilder(jobDescription));
        return Add(jobDescription);
    }

    /// <inheritdoc />
    /// <param name="targetDelegate">The delegate whose target object and method define the job.</param>
    /// <param name="configure">Optional job-description configuration.</param>
    /// <returns>The newly registered job.</returns>
    public IJob Add(Delegate targetDelegate, Action<IJobDescriptionBuilder>? configure = null)
    {
        var targetObject = targetDelegate.Target;
        var targetMethod = targetDelegate.Method;
        var jobDescription = new JobDescription(Guid.NewGuid().ToString(), targetObject, targetMethod);

        configure?.Invoke(new JobDescriptionBuilder(jobDescription));
        return Add(jobDescription);
    }

    /// <inheritdoc />
    /// <typeparam name="T">The target-object type referenced by the expression.</typeparam>
    /// <param name="targetDelegate">Selects the method to invoke without executing it.</param>
    /// <param name="configure">Optional job-description configuration.</param>
    /// <returns>The newly registered job.</returns>
    public IJob Add<T>(Expression<Func<T, Delegate>> targetDelegate, Action<IJobDescriptionBuilder>? configure = null)
    {
        var targetMethod = ResolveMethodCall(targetDelegate) ?? throw new InvalidOperationException("Could not resolve method from expression.");
        var jobDescription = new JobDescription(Guid.NewGuid().ToString(), null, targetMethod);

        configure?.Invoke(new JobDescriptionBuilder(jobDescription));
        return Add(jobDescription);
    }

    /// <inheritdoc />
    /// <param name="job">The job to execute.</param>
    /// <returns>The completed execution task.</returns>
    public IJobTask Execute(IJob job)
    {
        return jobTaskService.Execute(job);
    }

    /// <inheritdoc />
    /// <param name="job">The job to execute.</param>
    /// <param name="cancellationToken">A token that can cancel execution.</param>
    /// <returns>A task producing the final job task.</returns>
    public Task<IJobTask> ExecuteAsync(IJob job, CancellationToken cancellationToken = default)
    {
        return jobTaskService.ExecuteAsync(job, cancellationToken);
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
}

