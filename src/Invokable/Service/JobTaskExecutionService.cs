using Invokable.Configuration;
using Invokable.Exceptions;
using Invokable.Factory;
using Invokable.Observability;
using Invokable.Storages;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Service;

/// <summary>Executes jobs, resolves their dependencies, and records the complete execution lifecycle.</summary>
/// <remarks>The service links caller cancellation with application shutdown when a host lifetime is available.</remarks>
public class JobTaskExecutionService : IJobTaskExecutionService
{
    private static readonly IReadOnlyDictionary<string, object?> EmptyArguments = new Dictionary<string, object?>();

    private readonly ILogger<JobTaskExecutionService> logger;
    private readonly IServiceScopeFactory serviceScopeFactory;
    private readonly IJobExecutionConditionService jobExecutionConditionService;
    private readonly IJobExecutionPipelineService executionPipelineService;
    private readonly IJobTargetObjectCacheService targetObjectCacheService;
    private readonly IJobQueueService jobQueueService;
    private readonly IHostApplicationLifetime? applicationLifetime;
    private readonly IInvokableEventPublisher? eventPublisher;
    private readonly IJobTaskJournalService journalService;
    private readonly IJobTaskStore? taskStore;
    private readonly JobTaskFactory jobTaskFactory;

    /// <summary>Creates a job-task execution service.</summary>
    /// <param name="logger">The logger receiving lifecycle and failure information.</param>
    /// <param name="serviceScopeFactory">Creates the scope used by each job execution.</param>
    /// <param name="jobExecutionConditionService">Evaluates conditions before the target method runs.</param>
    /// <param name="executionPipelineService">Runs the configured middleware pipeline.</param>
    /// <param name="targetObjectCacheService">Creates and releases target objects according to job lifetime settings.</param>
    /// <param name="jobQueueService">Admits executions against the concurrency limit and queue settings of a job.</param>
    /// <param name="journalService">The journal service owning the journal of every execution.</param>
    /// <param name="applicationLifetime">Optional host lifetime used to cancel work during shutdown.</param>
    /// <param name="eventPublisher">Optional publisher for lifecycle events.</param>
    /// <param name="taskStore">Optional store persisting the job task at every lifecycle transition.</param>
    /// <param name="jobTaskFactory">Optional factory mapping between live job tasks and persistable records.</param>
    public JobTaskExecutionService(ILogger<JobTaskExecutionService> logger, IServiceScopeFactory serviceScopeFactory, IJobExecutionConditionService jobExecutionConditionService, IJobExecutionPipelineService executionPipelineService, IJobTargetObjectCacheService targetObjectCacheService, IJobQueueService jobQueueService, IJobTaskJournalService journalService, IHostApplicationLifetime? applicationLifetime = null, IInvokableEventPublisher? eventPublisher = null, IJobTaskStore? taskStore = null, JobTaskFactory? jobTaskFactory = null)
    {
        this.logger = logger;
        this.serviceScopeFactory = serviceScopeFactory;
        this.jobExecutionConditionService = jobExecutionConditionService;
        this.executionPipelineService = executionPipelineService;
        this.targetObjectCacheService = targetObjectCacheService;
        this.jobQueueService = jobQueueService;
        this.journalService = journalService;
        this.taskStore = taskStore;
        this.jobTaskFactory = jobTaskFactory ?? new JobTaskFactory();
        this.applicationLifetime = applicationLifetime;
        this.eventPublisher = eventPublisher;
    }

    /// <inheritdoc />
    /// <param name="job">The job to execute synchronously.</param>
    /// <param name="arguments">Optional argument values for target-method parameters, keyed by parameter name.</param>
    /// <returns>The task containing the final execution state and result.</returns>
    public IJobTask Execute(IJob job, IReadOnlyDictionary<string, object?>? arguments = null)
    {
        ArgumentNullException.ThrowIfNull(job);

        var jobTask = CreateJobTask(job, arguments);
        var linkedCancellationSource = CreateLinkedCancellationSource(default, jobTask);
        jobTask.CancellationToken = linkedCancellationSource.Token;
        UpsertTaskAsync(jobTask).GetAwaiter().GetResult();

        if (!job.Enabled)
        {
            SkipJobTask(jobTask, "Job execution was skipped because the job is disabled.").GetAwaiter().GetResult();
            return jobTask;
        }

        if (job.MaxConcurrency.HasValue)
        {
            if (AdmitWithQueue(jobTask, linkedCancellationSource) == JobQueueAdmission.Skipped)
            {
                SkipJobTask(jobTask, "Job execution was skipped because the concurrency limit of the job is reached.").GetAwaiter().GetResult();
            }
            else
            {
                jobTask.Task.GetAwaiter().GetResult();
            }
        }
        else
        {
            ExecuteLifecycleAsync(jobTask, linkedCancellationSource).GetAwaiter().GetResult();
        }

        return jobTask;
    }

    /// <inheritdoc />
    /// <param name="job">The job whose conditions, pipeline, and target method are executed.</param>
    /// <param name="cancellationToken">A token that cancels execution before or during asynchronous work.</param>
    /// <param name="arguments">Optional argument values for target-method parameters, keyed by parameter name.</param>
    /// <returns>A task completing with the job task handle while execution continues in the background.</returns>
    public async Task<IJobTask> ExecuteAsync(IJob job, CancellationToken cancellationToken = default, IReadOnlyDictionary<string, object?>? arguments = null)
    {
        ArgumentNullException.ThrowIfNull(job);

        var jobTask = CreateJobTask(job, arguments);
        var linkedCancellationSource = CreateLinkedCancellationSource(cancellationToken, jobTask);
        jobTask.CancellationToken = linkedCancellationSource.Token;
        await UpsertTaskAsync(jobTask);

        if (!job.Enabled)
        {
            await SkipJobTask(jobTask, "Job execution was skipped because the job is disabled.");
            return jobTask;
        }

        if (job.MaxConcurrency.HasValue)
        {
            if (AdmitWithQueue(jobTask, linkedCancellationSource) == JobQueueAdmission.Skipped)
            {
                await SkipJobTask(jobTask, "Job execution was skipped because the concurrency limit of the job is reached.");
            }
        }
        else
        {
            _ = Task.Run(() => ExecuteLifecycleAsync(jobTask, linkedCancellationSource));
        }

        return jobTask;
    }

    /// <summary>Admits a job task through the queue service, which starts it immediately, queues it, or skips it.</summary>
    /// <param name="jobTask">The job task to admit.</param>
    /// <param name="linkedCancellationSource">The linked cancellation source owned by the execution lifecycle.</param>
    /// <returns>The admission decision of the queue service.</returns>
    private JobQueueAdmission AdmitWithQueue(JobTask jobTask, CancellationTokenSource linkedCancellationSource)
    {
        return jobQueueService.Admit(
            jobTask.Job,
            jobTask,
            linkedCancellationSource,
            () => Task.Run(() => ExecuteLifecycleAsync(jobTask, linkedCancellationSource)));
    }

    /// <summary>Marks a job task as skipped before it starts, and completes it immediately.</summary>
    /// <param name="jobTask">The job task to skip.</param>
    /// <param name="message">The status message recorded for the skip.</param>
    private async Task SkipJobTask(JobTask jobTask, string message)
    {
        jobTask.Status = new JobTaskStatus(JobTaskStatusEnum.Skipped, message);
        jobTask.EndDate = DateTime.UtcNow;
        jobTask.CompletionSource.TrySetResult();
        await UpsertTaskAsync(jobTask);
        PublishEventFireAndForget(new JobExecutionEvent(JobExecutionEventType.Skipped, jobTask, message: jobTask.Status.Message));
    }

    /// <summary>Creates the job task for an execution and records its effective arguments.</summary>
    /// <remarks>Argument names without a matching target-method parameter are rejected before the job task is created.</remarks>
    private static JobTask CreateJobTask(IJob job, IReadOnlyDictionary<string, object?>? arguments)
    {
        return new JobTask(job, DateTime.UtcNow)
        {
            Arguments = MergeArguments(job, arguments)
        };
    }

    /// <summary>Merges the explicit execution arguments with the default arguments of the job; explicit values win per parameter name.</summary>
    private static IReadOnlyDictionary<string, object?> MergeArguments(IJob job, IReadOnlyDictionary<string, object?>? arguments)
    {
        var parameterNames = job.TargetMethod.GetParameters()
            .Select(parameter => parameter.Name!)
            .ToHashSet(StringComparer.Ordinal);

        if (arguments is not null)
        {
            foreach (var argumentName in arguments.Keys)
            {
                if (!parameterNames.Contains(argumentName))
                {
                    throw new JobArgumentMismatchException(argumentName, job.TargetMethod, "the target method has no parameter with this name.");
                }
            }
        }

        if (job.DefaultArguments.Count == 0)
        {
            return arguments ?? EmptyArguments;
        }

        if (arguments is null || arguments.Count == 0)
        {
            return job.DefaultArguments;
        }

        var merged = new Dictionary<string, object?>(job.DefaultArguments);
        foreach (var argument in arguments)
        {
            merged[argument.Key] = argument.Value;
        }

        return merged;
    }

    /// <summary>Runs the execution lifecycle of a job task through conditions, middleware, and target invocation.</summary>
    /// <param name="jobTask">The job task that receives the lifecycle updates.</param>
    /// <param name="linkedCancellationSource">The linked cancellation source owned by this lifecycle.</param>
    /// <returns>A task that completes when the lifecycle has finished.</returns>
    private async Task ExecuteLifecycleAsync(JobTask jobTask, CancellationTokenSource linkedCancellationSource)
    {
        using var linkedSource = linkedCancellationSource;
        var job = jobTask.Job;

        // The timeout source is part of the effective token chain, so asynchronous target methods abort cooperatively.
        using var timeoutSource = job.Timeout.HasValue ? new CancellationTokenSource(job.Timeout.Value) : null;
        using var effectiveSource = timeoutSource is null
            ? null
            : CancellationTokenSource.CreateLinkedTokenSource(linkedSource.Token, timeoutSource.Token);
        var effectiveCancellationToken = effectiveSource?.Token ?? linkedSource.Token;

        CancellationTokenRegistration timeoutRegistration = default;
        if (timeoutSource is not null)
        {
            timeoutRegistration = timeoutSource.Token.Register(() => MarkTimedOut(jobTask, job, job.Timeout!.Value));
        }

        using var loggingScope = logger.BeginScope(new Dictionary<string, object>
        {
            ["JobTaskId"] = jobTask.JobTaskId,
            ["JobName"] = job.Name
        });
        JobExecutionContext? executionContext = null;
        JobTaskLogger? jobLogger = null;

        try
        {
            await using var serviceScope = serviceScopeFactory.CreateAsyncScope();
            var scopedServiceProvider = serviceScope.ServiceProvider;
            jobLogger = CreateJobLogger(job, jobTask, scopedServiceProvider);
            executionContext = new JobExecutionContext(jobTask, scopedServiceProvider, jobTask.SignalDate, jobLogger);

            effectiveCancellationToken.ThrowIfCancellationRequested();
            jobTask.StartDate = DateTime.UtcNow;
            logger.LogInformation("Job execution started.");
            jobLogger.LogInformation("Job execution started.");
            await UpsertTaskAsync(jobTask);
            await PublishEventAsync(new JobExecutionEvent(JobExecutionEventType.Started, executionContext), effectiveCancellationToken);

            if (!await ProcessExecutionConditionsAsync(executionContext, jobTask, effectiveCancellationToken))
            {
                return;
            }

            await ProcessExecutionPipelineAsync(executionContext, jobTask, effectiveCancellationToken);
            await PublishEventAsync(new JobExecutionEvent(JobExecutionEventType.Completed, executionContext), effectiveCancellationToken);
        }
        catch (OperationCanceledException) when (effectiveCancellationToken.IsCancellationRequested)
        {
            if (job.Timeout.HasValue && timeoutSource is not null && timeoutSource.IsCancellationRequested)
            {
                await TrySetTerminalStatus(jobTask, new JobTaskStatus(JobTaskStatusEnum.TimedOut, $"Job execution timed out after {job.Timeout.Value}."));
                logger.LogWarning("Job execution timed out after {Timeout}.", job.Timeout.Value);
                if (executionContext is not null)
                {
                    await PublishEventAsync(new JobExecutionEvent(JobExecutionEventType.TimedOut, executionContext, message: jobTask.Status.Message), CancellationToken.None);
                }
            }
            else
            {
                await TrySetTerminalStatus(jobTask, new JobTaskStatus(JobTaskStatusEnum.Cancelled, "Job execution was cancelled."));
                logger.LogWarning("Job execution was cancelled.");
                if (executionContext is not null)
                {
                    await PublishEventAsync(new JobExecutionEvent(JobExecutionEventType.Cancelled, executionContext, message: jobTask.Status.Message), CancellationToken.None);
                }
            }
        }
        catch (Exception exception)
        {
            await TrySetTerminalStatus(jobTask, new JobTaskStatus(JobTaskStatusEnum.Failed, exception.Message));
            logger.LogError(exception, "Job execution failed.");
            jobLogger?.LogError(exception, "Job execution failed: {Message}", exception.Message);
            if (executionContext is not null)
            {
                await PublishEventAsync(new JobExecutionEvent(JobExecutionEventType.Failed, executionContext, exception), CancellationToken.None);
            }
        }
        finally
        {
            timeoutRegistration.Dispose();

            if (!jobTask.EndDate.HasValue)
            {
                jobTask.EndDate = DateTime.UtcNow;
            }

            logger.LogDebug(
                "Job execution ended with status {JobTaskStatus}. Execution duration: {ExecutionDuration}. Total duration: {TotalDuration}.",
                jobTask.Status.Status,
                jobTask.ExecutionDuration,
                jobTask.TotalDuration);
            jobLogger?.LogInformation("Job execution ended with status {JobTaskStatus}.", jobTask.Status.Status);
            jobLogger?.Dispose();
            await UpsertTaskAsync(jobTask);

            if (jobTask.CompletionSource.TrySetResult() && job.MaxConcurrency.HasValue)
            {
                jobQueueService.OnExecutionCompleted(job);
            }
        }
    }

    /// <summary>Creates the job task logger; every entry is recorded through the journal service and forwarded according to the logger kind of the job.</summary>
    /// <param name="job">The job whose logger kind and custom logger are applied.</param>
    /// <param name="jobTask">The job task whose journal receives every entry.</param>
    /// <param name="scopedServiceProvider">The scoped provider used to resolve the logging of the host application.</param>
    /// <returns>The logger of the execution.</returns>
    private JobTaskLogger CreateJobLogger(IJob job, JobTask jobTask, IServiceProvider scopedServiceProvider)
    {
        ILogger target = job.LoggerKind switch
        {
            JobLoggerKind.Custom => job.Logger ?? NullLogger.Instance,
            JobLoggerKind.Application => scopedServiceProvider.GetService<ILoggerFactory>()?.CreateLogger(job.Name) ?? NullLogger.Instance,
            _ => NullLogger.Instance
        };

        return new JobTaskLogger(jobTask, journalService, target);
    }

    /// <summary>Persists the current state of the job task when a store is registered; never throws into the lifecycle.</summary>
    /// <param name="jobTask">The job task to persist.</param>
    private async Task UpsertTaskAsync(JobTask jobTask)
    {
        if (taskStore is null)
        {
            return;
        }

        try
        {
            await taskStore.UpsertAsync(jobTaskFactory.CreateRecord(jobTask), CancellationToken.None);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Persisting the job task {JobTaskId} failed.", jobTask.JobTaskId);
        }
    }

    /// <summary>Sets a terminal status of a job task unless it is already terminal; guards against races with the timeout timer.</summary>
    /// <param name="jobTask">The job task to update.</param>
    /// <param name="status">The terminal status to set.</param>
    /// <returns><see langword="true"/> when the status was set.</returns>
    private async Task<bool> TrySetTerminalStatus(JobTask jobTask, JobTaskStatus status)
    {
        if (jobTask.Status.Status is not (JobTaskStatusEnum.Pending or JobTaskStatusEnum.Running))
        {
            return false;
        }

        jobTask.Status = status;
        await UpsertTaskAsync(jobTask);
        return true;
    }

    /// <summary>Marks a job task as timed out when its timeout elapses; synchronous target methods cannot be interrupted, so this closes the bookkeeping while their thread may still run.</summary>
    /// <param name="jobTask">The job task to time out.</param>
    /// <param name="job">The job of the execution.</param>
    /// <param name="timeout">The configured timeout.</param>
    private void MarkTimedOut(JobTask jobTask, IJob job, TimeSpan timeout)
    {
        if (!TrySetTerminalStatus(jobTask, new JobTaskStatus(JobTaskStatusEnum.TimedOut, $"Job execution timed out after {timeout}.")).GetAwaiter().GetResult())
        {
            return;
        }

        if (!jobTask.EndDate.HasValue)
        {
            jobTask.EndDate = DateTime.UtcNow;
        }

        logger.LogWarning("Job execution {JobTaskId} timed out after {Timeout}.", jobTask.JobTaskId, timeout);

        if (jobTask.CompletionSource.TrySetResult() && job.MaxConcurrency.HasValue)
        {
            jobQueueService.OnExecutionCompleted(job);
        }
    }

    private async Task PublishEventAsync(JobExecutionEvent executionEvent, CancellationToken cancellationToken)
    {
        if (eventPublisher is not null)
        {
            await eventPublisher.PublishAsync(executionEvent, cancellationToken);
        }
    }

    /// <summary>Publishes an event raised outside the execution lifecycle, for example at admission time, without waiting for its handlers.</summary>
    /// <param name="executionEvent">The event to publish.</param>
    private void PublishEventFireAndForget(JobExecutionEvent executionEvent)
    {
        if (eventPublisher is null)
        {
            return;
        }

        _ = PublishEventSafelyAsync(executionEvent);
    }

    private async Task PublishEventSafelyAsync(JobExecutionEvent executionEvent)
    {
        try
        {
            await eventPublisher!.PublishAsync(executionEvent, CancellationToken.None);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Publishing the job execution event {EventType} failed.", executionEvent.Type);
        }
    }

    private CancellationTokenSource CreateLinkedCancellationSource(CancellationToken cancellationToken, JobTask jobTask)
    {
        if (applicationLifetime is null)
        {
            return CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, jobTask.CancellationSource.Token);
        }

        return CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, applicationLifetime.ApplicationStopping, jobTask.CancellationSource.Token);
    }

    private async Task<bool> ProcessExecutionConditionsAsync(JobExecutionContext jobExecutionContext, JobTask jobTask, CancellationToken cancellationToken)
    {
        jobTask.Status = new JobTaskStatus(JobTaskStatusEnum.Pending, "Checking execution conditions");
        logger.LogDebug("Processing execution conditions.");

        var executionConditionResult = await jobExecutionConditionService.CheckExecutionConditionsAsync(jobExecutionContext, cancellationToken);

        if (!executionConditionResult.CanExecute)
        {
            await TrySetTerminalStatus(jobTask, new JobTaskStatus(JobTaskStatusEnum.Skipped, executionConditionResult.Message));
            logger.LogWarning("Job {JobName} skipped due to execution conditions: {Reason}", jobTask.Job.Name, executionConditionResult.Message);
            await PublishEventAsync(new JobExecutionEvent(JobExecutionEventType.Skipped, jobExecutionContext, message: executionConditionResult.Message), cancellationToken);
            return false;
        }

        logger.LogDebug("Execution conditions completed successfully.");
        return true;
    }

    private async Task ProcessExecutionPipelineAsync(JobExecutionContext jobExecutionContext, JobTask jobTask, CancellationToken cancellationToken)
    {
        jobTask.Status = new JobTaskStatus(JobTaskStatusEnum.Pending, "Execute execution pipeline");
        logger.LogDebug("Processing execution pipeline.");

        await executionPipelineService.ExecuteAsync(
            jobExecutionContext,
            () => ExecuteJobAsync(jobExecutionContext, jobTask, cancellationToken),
            cancellationToken);
    }

    private async Task ExecuteJobAsync(IJobExecutionContext executionContext, JobTask jobTask, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        jobTask.Status = new JobTaskStatus(JobTaskStatusEnum.Running, "Executing job");
        await UpsertTaskAsync(jobTask);
        logger.LogDebug("Invoking target method {TargetMethod}.", jobTask.Job.TargetMethod.Name);

        var targetObject = targetObjectCacheService.GetTargetObject(jobTask.Job, executionContext.ServiceProvider);
        try
        {
            jobTask.Result = await InvokeJobAsync(jobTask.Job, targetObject, executionContext, cancellationToken);
        }
        finally
        {
            targetObjectCacheService.ReleaseTargetObject(jobTask.Job, targetObject);
        }

        cancellationToken.ThrowIfCancellationRequested();
        await TrySetTerminalStatus(jobTask, new JobTaskStatus(JobTaskStatusEnum.Completed, "Job completed"));
        logger.LogDebug("Job execution completed successfully.");
    }

    /// <summary>Invokes the target method; unwraps the TargetInvocationException while preserving the original stack trace.</summary>
    private static object? InvokeTargetMethod(IJob job, object? targetObject, IJobExecutionContext executionContext, CancellationToken cancellationToken)
    {
        try
        {
            return job.TargetMethod.Invoke(targetObject, ResolveParameters(job, executionContext, cancellationToken));
        }
        catch (TargetInvocationException exception) when (exception.InnerException is not null)
        {
            // Preserves the original stack trace so the debugger and the log point at the code that threw.
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
            throw;   // unreachable; satisfies definite assignment
        }
    }

    private static async Task<object?> InvokeJobAsync(IJob job, object? targetObject, IJobExecutionContext executionContext, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(job);
        ArgumentNullException.ThrowIfNull(executionContext);

        object? invocationResult = InvokeTargetMethod(job, targetObject, executionContext, cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();

        if (invocationResult is Task task)
        {
            await task.WaitAsync(cancellationToken);
            return GetTaskResult(task);
        }

        if (invocationResult is ValueTask valueTask)
        {
            await valueTask.AsTask().WaitAsync(cancellationToken);
            return null;
        }

        if (invocationResult is not null && IsValueTaskOfT(invocationResult.GetType()))
        {
            var valueTaskAsTask = (Task)invocationResult.GetType().GetMethod(nameof(ValueTask<int>.AsTask))!.Invoke(invocationResult, null)!;
            await valueTaskAsTask.WaitAsync(cancellationToken);
            return GetTaskResult(valueTaskAsTask);
        }

        return invocationResult;
    }

    private static object?[] ResolveParameters(IJob job, IJobExecutionContext executionContext, CancellationToken cancellationToken)
    {
        var parameters = job.TargetMethod.GetParameters();
        if (parameters.Length == 0)
        {
            return Array.Empty<object?>();
        }

        var resolvedArguments = new object?[parameters.Length];
        var effectiveArguments = executionContext.JobTask.Arguments;
        var nullabilityContext = new NullabilityInfoContext();
        JobDescriptionCollection? descriptions = null;

        for (var index = 0; index < parameters.Length; index++)
        {
            var parameter = parameters[index];
            var parameterType = parameter.ParameterType;

            // Explicit and default arguments win over context, cancellation token, and dependency injection.
            if (parameter.Name is not null && effectiveArguments.TryGetValue(parameter.Name, out var argumentValue))
            {
                if (argumentValue is not null && !parameterType.IsInstanceOfType(argumentValue))
                {
                    throw new JobArgumentMismatchException(parameter.Name!, job.TargetMethod, $"the value of type '{argumentValue.GetType()}' is not assignable to the parameter type '{parameterType}'.");
                }

                if (argumentValue is null && !IsNullableParameter(parameter, parameterType, nullabilityContext))
                {
                    throw new JobArgumentMismatchException(parameter.Name!, job.TargetMethod, "the value is null and the parameter is not nullable.");
                }

                resolvedArguments[index] = argumentValue;
                continue;
            }

            if (parameterType.IsInstanceOfType(executionContext))
            {
                resolvedArguments[index] = executionContext;
                continue;
            }

            if (parameterType == typeof(CancellationToken))
            {
                resolvedArguments[index] = cancellationToken;
                continue;
            }

            if (parameterType == typeof(ILogger))
            {
                resolvedArguments[index] = executionContext.Logger;
                continue;
            }

            // Feature handles are injected by Invokable itself; the executing job determines the scope of the feature.
            if (parameterType is { IsGenericType: true } && parameterType.GetGenericTypeDefinition() == typeof(IFeature<>))
            {
                descriptions ??= executionContext.ServiceProvider.GetService<JobDescriptionCollection>();
                resolvedArguments[index] = CreateJobFeature(job, descriptions, parameterType);
                continue;
            }

            resolvedArguments[index] = executionContext.ServiceProvider.GetService(parameterType);
            if (resolvedArguments[index] is not null)
            {
                continue;
            }

            if (!IsNullableParameter(parameter, parameterType, nullabilityContext))
            {
                throw new JobParameterResolutionException(parameter.Name ?? $"Parameter{index}", parameterType, job.TargetMethod);
            }
        }

        return resolvedArguments;
    }

    private static object CreateJobFeature(IJob job, JobDescriptionCollection? descriptions, Type parameterType)
    {
        var featureType = parameterType.GetGenericArguments()[0];
        var featureValue = descriptions?.Find(job.Id) is { } description
            && description.Features.TryGetValue(featureType, out var stored)
            && featureType.IsInstanceOfType(stored)
            ? stored
            : null;

        return Activator.CreateInstance(typeof(InjectableFeature<>).MakeGenericType(featureType), featureValue)!;
    }

    private static bool IsNullableParameter(ParameterInfo parameter, Type parameterType, NullabilityInfoContext nullabilityContext)
    {
        return parameterType.IsValueType
            ? Nullable.GetUnderlyingType(parameterType) is not null
            : nullabilityContext.Create(parameter).ReadState == NullabilityState.Nullable;
    }

    private static bool IsValueTaskOfT(Type type) =>
        type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ValueTask<>);

    private static object? GetTaskResult(Task task)
    {
        var resultProperty = task.GetType().GetProperty("Result");
        return resultProperty?.GetValue(task);
    }
}