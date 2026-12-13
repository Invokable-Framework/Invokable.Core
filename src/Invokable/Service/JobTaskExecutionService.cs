using Invokable.Exceptions;
using Invokable.Factory;
using Invokable.Observability;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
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
    private readonly ILogger<JobTaskExecutionService> logger;
    private readonly IServiceScopeFactory serviceScopeFactory;
    private readonly IJobExecutionConditionService jobExecutionConditionService;
    private readonly IJobExecutionPipelineService executionPipelineService;
    private readonly IJobTargetObjectCacheService targetObjectCacheService;
    private readonly IHostApplicationLifetime? applicationLifetime;
    private readonly IInvokableEventPublisher? eventPublisher;

    /// <summary>Creates a job-task execution service.</summary>
    /// <param name="logger">The logger receiving lifecycle and failure information.</param>
    /// <param name="serviceScopeFactory">Creates the scope used by each job execution.</param>
    /// <param name="jobExecutionConditionService">Evaluates conditions before the target method runs.</param>
    /// <param name="executionPipelineService">Runs the configured middleware pipeline.</param>
    /// <param name="targetObjectCacheService">Creates and releases target objects according to job lifetime settings.</param>
    /// <param name="applicationLifetime">Optional host lifetime used to cancel work during shutdown.</param>
    /// <param name="eventPublisher">Optional publisher for lifecycle events.</param>
    public JobTaskExecutionService(ILogger<JobTaskExecutionService> logger, IServiceScopeFactory serviceScopeFactory, IJobExecutionConditionService jobExecutionConditionService, IJobExecutionPipelineService executionPipelineService, IJobTargetObjectCacheService targetObjectCacheService, IHostApplicationLifetime? applicationLifetime = null, IInvokableEventPublisher? eventPublisher = null)
    {
        this.logger = logger;
        this.serviceScopeFactory = serviceScopeFactory;
        this.jobExecutionConditionService = jobExecutionConditionService;
        this.executionPipelineService = executionPipelineService;
        this.targetObjectCacheService = targetObjectCacheService;
        this.applicationLifetime = applicationLifetime;
        this.eventPublisher = eventPublisher;
    }

    /// <inheritdoc />
    /// <param name="job">The job to execute synchronously.</param>
    /// <returns>The task containing the final execution state and result.</returns>
    public IJobTask Execute(IJob job)
    {
        ArgumentNullException.ThrowIfNull(job);

        var jobTask = new JobTask(job, DateTime.UtcNow);
        var linkedCancellationSource = CreateLinkedCancellationSource(default, jobTask);
        jobTask.CancellationToken = linkedCancellationSource.Token;
        ExecuteLifecycleAsync(jobTask, linkedCancellationSource).GetAwaiter().GetResult();
        return jobTask;
    }

    /// <inheritdoc />
    /// <param name="job">The job whose conditions, pipeline, and target method are executed.</param>
    /// <param name="cancellationToken">A token that cancels execution before or during asynchronous work.</param>
    /// <returns>A task completing with the job task handle while execution continues in the background.</returns>
    public Task<IJobTask> ExecuteAsync(IJob job, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(job);

        var jobTask = new JobTask(job, DateTime.UtcNow);
        var linkedCancellationSource = CreateLinkedCancellationSource(cancellationToken, jobTask);
        jobTask.CancellationToken = linkedCancellationSource.Token;
        _ = Task.Run(() => ExecuteLifecycleAsync(jobTask, linkedCancellationSource));

        return Task.FromResult<IJobTask>(jobTask);
    }

    /// <summary>Runs the execution lifecycle of a job task through conditions, middleware, and target invocation.</summary>
    /// <param name="jobTask">The job task that receives the lifecycle updates.</param>
    /// <param name="linkedCancellationSource">The linked cancellation source owned by this lifecycle.</param>
    /// <returns>A task that completes when the lifecycle has finished.</returns>
    private async Task ExecuteLifecycleAsync(JobTask jobTask, CancellationTokenSource linkedCancellationSource)
    {
        using var linkedSource = linkedCancellationSource;
        var effectiveCancellationToken = linkedSource.Token;
        var job = jobTask.Job;

        using var loggingScope = logger.BeginScope(new Dictionary<string, object>
        {
            ["JobTaskId"] = jobTask.JobTaskId,
            ["JobName"] = job.Name
        });
        JobExecutionContext? executionContext = null;

        try
        {
            await using var serviceScope = serviceScopeFactory.CreateAsyncScope();
            var scopedServiceProvider = serviceScope.ServiceProvider;
            executionContext = new JobExecutionContext(jobTask, scopedServiceProvider, jobTask.SignalDate);

            effectiveCancellationToken.ThrowIfCancellationRequested();
            jobTask.StartDate = DateTime.UtcNow;
            logger.LogInformation("Job execution started.");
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
            jobTask.Status = new JobTaskStatus(JobTaskStatusEnum.Cancelled, "Job execution was cancelled.");
            logger.LogWarning("Job execution was cancelled.");
            if (executionContext is not null)
            {
                await PublishEventAsync(new JobExecutionEvent(JobExecutionEventType.Cancelled, executionContext, message: jobTask.Status.Message), CancellationToken.None);
            }
        }
        catch (Exception exception)
        {
            jobTask.Status = new JobTaskStatus(JobTaskStatusEnum.Failed, exception.Message);
            logger.LogError(exception, "Job execution failed.");
            if (executionContext is not null)
            {
                await PublishEventAsync(new JobExecutionEvent(JobExecutionEventType.Failed, executionContext, exception), CancellationToken.None);
            }
        }
        finally
        {
            jobTask.EndDate = DateTime.UtcNow;
            logger.LogDebug(
                "Job execution ended with status {JobTaskStatus}. Execution duration: {ExecutionDuration}. Total duration: {TotalDuration}.",
                jobTask.Status.Status,
                jobTask.ExecutionDuration,
                jobTask.TotalDuration);
            jobTask.CompletionSource.TrySetResult();
        }
    }

    private async Task PublishEventAsync(JobExecutionEvent executionEvent, CancellationToken cancellationToken)
    {
        if (eventPublisher is not null)
        {
            await eventPublisher.PublishAsync(executionEvent, cancellationToken);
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
            jobTask.Status = new JobTaskStatus(JobTaskStatusEnum.Skipped, executionConditionResult.Message);
            logger.LogWarning("Job {JobName} skipped due to execution conditions: {Reason}", jobTask.Job.Name, executionConditionResult.Message);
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
        jobTask.Status = new JobTaskStatus(JobTaskStatusEnum.Completed, "Job completed");
        logger.LogDebug("Job execution completed successfully.");
    }

    private static async Task<object?> InvokeJobAsync(IJob job, object? targetObject, IJobExecutionContext executionContext, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(job);
        ArgumentNullException.ThrowIfNull(executionContext);

        object? invocationResult;

        try
        {
            invocationResult = job.TargetMethod.Invoke(targetObject, ResolveParameters(job, executionContext, cancellationToken));
        }
        catch (TargetInvocationException exception) when (exception.InnerException is not null)
        {
            throw exception.InnerException;
        }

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

        var arguments = new object?[parameters.Length];
        var nullabilityContext = new NullabilityInfoContext();

        for (var index = 0; index < parameters.Length; index++)
        {
            var parameter = parameters[index];
            var parameterType = parameter.ParameterType;

            if (parameterType.IsInstanceOfType(executionContext))
            {
                arguments[index] = executionContext;
                continue;
            }

            if (parameterType == typeof(CancellationToken))
            {
                arguments[index] = cancellationToken;
                continue;
            }

            arguments[index] = executionContext.ServiceProvider.GetService(parameterType);
            if (arguments[index] is not null)
            {
                continue;
            }

            var isNullable = parameterType.IsValueType
                ? Nullable.GetUnderlyingType(parameterType) is not null
                : nullabilityContext.Create(parameter).ReadState == NullabilityState.Nullable;

            if (!isNullable)
            {
                throw new JobParameterResolutionException(parameter.Name ?? $"Parameter{index}", parameterType, job.TargetMethod);
            }
        }

        return arguments;
    }

    private static bool IsValueTaskOfT(Type type) =>
        type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ValueTask<>);

    private static object? GetTaskResult(Task task)
    {
        var resultProperty = task.GetType().GetProperty("Result");
        return resultProperty?.GetValue(task);
    }
}