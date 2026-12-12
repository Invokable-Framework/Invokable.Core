using Invokable.Exceptions;
using Invokable.Factory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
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

    public JobTaskExecutionService(ILogger<JobTaskExecutionService> logger, IServiceScopeFactory serviceScopeFactory, IJobExecutionConditionService jobExecutionConditionService, IJobExecutionPipelineService executionPipelineService, IJobTargetObjectCacheService targetObjectCacheService, IHostApplicationLifetime? applicationLifetime = null)
    {
        this.logger = logger;
        this.serviceScopeFactory = serviceScopeFactory;
        this.jobExecutionConditionService = jobExecutionConditionService;
        this.executionPipelineService = executionPipelineService;
        this.targetObjectCacheService = targetObjectCacheService;
        this.applicationLifetime = applicationLifetime;
    }

    public IJobTask Execute(IJob job)
    {
        return ExecuteAsync(job).GetAwaiter().GetResult();
    }

    public async Task<IJobTask> ExecuteAsync(IJob job, CancellationToken cancellationToken = default)
    {
        var jobTask = new JobTask(job);
        using var linkedCancellationSource = CreateLinkedCancellationSource(cancellationToken);
        var effectiveCancellationToken = linkedCancellationSource?.Token ?? cancellationToken;

        try
        {
            await using var serviceScope = serviceScopeFactory.CreateAsyncScope();
            var scopedServiceProvider = serviceScope.ServiceProvider;
            var jobExecutionContext = new JobExecutionContext(jobTask, scopedServiceProvider, DateTime.UtcNow);

            effectiveCancellationToken.ThrowIfCancellationRequested();

            if (!await ProcessExecutionConditionsAsync(jobExecutionContext, jobTask, effectiveCancellationToken))
            {
                return jobTask;
            }

            await ProcessExecutionPipelineAsync(jobExecutionContext, jobTask, effectiveCancellationToken);
        }
        catch (OperationCanceledException) when (effectiveCancellationToken.IsCancellationRequested)
        {
            jobTask.Status = new JobTaskStatus(JobTaskStatusEnum.Cancelled, "Job execution was cancelled.");
            logger.LogInformation("Job execution {JobName} was cancelled", jobTask.Job.Name);
        }
        catch (Exception exception)
        {
            jobTask.Status = new JobTaskStatus(JobTaskStatusEnum.Failed, exception.Message);
            logger.LogError(exception, "Job {JobName} failed", jobTask.Job.Name);
        }

        return jobTask;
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

        var executionConditionResult = await jobExecutionConditionService.CheckExecutionConditionsAsync(jobExecutionContext, cancellationToken);

        if (!executionConditionResult.CanExecute)
        {
            jobTask.Status = new JobTaskStatus(JobTaskStatusEnum.Skipped, executionConditionResult.Message);
            logger.LogWarning("Job {JobName} skipped due to execution conditions: {Reason}", jobTask.Job.Name, executionConditionResult.Message);
            return false;
        }

        return true;
    }

    private async Task ProcessExecutionPipelineAsync(JobExecutionContext jobExecutionContext, JobTask jobTask, CancellationToken cancellationToken)
    {
        jobTask.Status = new JobTaskStatus(JobTaskStatusEnum.Pending, "Execute execution pipeline");

        await executionPipelineService.ExecuteAsync(
            jobExecutionContext,
            () => ExecuteJobAsync(jobExecutionContext, jobTask, cancellationToken),
            cancellationToken);
    }

    private async Task ExecuteJobAsync(IJobExecutionContext executionContext, JobTask jobTask, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        jobTask.Status = new JobTaskStatus(JobTaskStatusEnum.Running, "Executing job");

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
        logger.LogInformation("Job execution {JobName} completed successfully", jobTask.Job.Name);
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