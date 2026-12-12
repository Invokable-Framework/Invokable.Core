using Invokable.Factory;
using Microsoft.Extensions.DependencyInjection;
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

    public JobTaskExecutionService(ILogger<JobTaskExecutionService> logger, IServiceScopeFactory serviceScopeFactory, IJobExecutionConditionService jobExecutionConditionService, IJobExecutionPipelineService executionPipelineService)
    {
        this.logger = logger;
        this.serviceScopeFactory = serviceScopeFactory;
        this.jobExecutionConditionService = jobExecutionConditionService;
        this.executionPipelineService = executionPipelineService;
    }

    public IJobTask Execute(IJob job)
    {
        return ExecuteAsync(job).GetAwaiter().GetResult();
    }

    public async Task<IJobTask> ExecuteAsync(IJob job, CancellationToken cancellationToken = default)
    {
        var jobTask = new JobTask(job);

        await using var serviceScope = serviceScopeFactory.CreateAsyncScope();
        var scopedServiceProvider = serviceScope.ServiceProvider;
        var jobExecutionContext = new JobExecutionContext(jobTask, scopedServiceProvider, DateTime.UtcNow);

        cancellationToken.ThrowIfCancellationRequested();

        if (!await ProcessExecutionConditionsAsync(jobExecutionContext, jobTask, cancellationToken))
        {
            return jobTask;
        }

        try
        {
            await ProcessExecutionPipelineAsync(jobExecutionContext, jobTask, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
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

        jobTask.Result = await InvokeJobAsync(jobTask.Job, cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();
        jobTask.Status = new JobTaskStatus(JobTaskStatusEnum.Completed, "Job completed");
        logger.LogInformation("Job execution {JobName} completed successfully", jobTask.Job.Name);
    }

    private static async Task<object?> InvokeJobAsync(IJob job, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(job);

        if (job.TargetMethod.GetParameters().Length != 0)
        {
            throw new InvalidOperationException($"Job '{job.Name}' targets method '{job.TargetMethod.Name}', which requires parameters. Only parameterless methods can be invoked.");
        }

        object? invocationResult;

        try
        {
            invocationResult = job.TargetMethod.Invoke(job.TargetObject, null);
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

    private static bool IsValueTaskOfT(Type type) =>
        type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ValueTask<>);

    private static object? GetTaskResult(Task task)
    {
        var resultProperty = task.GetType().GetProperty("Result");
        return resultProperty?.GetValue(task);
    }
}