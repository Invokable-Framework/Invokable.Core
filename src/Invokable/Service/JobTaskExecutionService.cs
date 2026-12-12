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

public class JobTaskExecutionService : IJobTaskExecutionService
{
    private readonly ILogger<JobTaskExecutionService> logger;
    private readonly IServiceScopeFactory serviceScopeFactory;
    private readonly IJobExecutionConditionService jobExecutionConditionService;
    private readonly IJobExecutionPipelineService executionPipelineService;
    private readonly IJobTargetObjectCacheService targetObjectCacheService;
    private readonly IHostApplicationLifetime? applicationLifetime;
    private readonly IInvokableEventPublisher? eventPublisher;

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

    public IJobTask Execute(IJob job)
    {
        return ExecuteAsync(job).GetAwaiter().GetResult();
    }

    public async Task<IJobTask> ExecuteAsync(IJob job, CancellationToken cancellationToken = default)
    {
        var jobTask = new JobTask(job, DateTime.UtcNow);
        using var loggingScope = logger.BeginScope(new Dictionary<string, object>
        {
            ["JobTaskId"] = jobTask.JobTaskId,
            ["JobName"] = job.Name
        });
        using var linkedCancellationSource = CreateLinkedCancellationSource(cancellationToken);
        var effectiveCancellationToken = linkedCancellationSource?.Token ?? cancellationToken;
        JobExecutionContext? executionContext = null;

        try
        {
            await using var serviceScope = serviceScopeFactory.CreateAsyncScope();
            var scopedServiceProvider = serviceScope.ServiceProvider;
            executionContext = new JobExecutionContext(jobTask, scopedServiceProvider, DateTime.UtcNow);

            effectiveCancellationToken.ThrowIfCancellationRequested();
            jobTask.StartDate = DateTime.UtcNow;
            logger.LogInformation("Job execution started.");
            await PublishEventAsync(new JobExecutionEvent(JobExecutionEventType.Started, executionContext), effectiveCancellationToken);

            if (!await ProcessExecutionConditionsAsync(executionContext, jobTask, effectiveCancellationToken))
            {
                return jobTask;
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
        }

        return jobTask;
    }

    private async Task PublishEventAsync(JobExecutionEvent executionEvent, CancellationToken cancellationToken)
    {
        if (eventPublisher is not null)
        {
            await eventPublisher.PublishAsync(executionEvent, cancellationToken);
        }
    }

    private CancellationTokenSource? CreateLinkedCancellationSource(CancellationToken cancellationToken)
    {
        if (applicationLifetime is null)
        {
            return null;
        }

        return CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, applicationLifetime.ApplicationStopping);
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