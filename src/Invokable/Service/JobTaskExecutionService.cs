using Invokable.Factory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;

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
        var jobTask = new JobTask(job);

        using (var serviceScope = serviceScopeFactory.CreateScope())
        {
            var scopedServiceProvider = serviceScope.ServiceProvider;
            var jobExecutionContext = new JobExecutionContext(jobTask, scopedServiceProvider, DateTime.UtcNow);

            if (!ProcessExecutionConditions(jobExecutionContext, jobTask))
            {
                return jobTask;
            }

            try
            {
                ProcessExecutionPipeline(jobExecutionContext, jobTask);
            }
            catch (Exception exception)
            {
                jobTask.Status = new JobTaskStatus(JobTaskStatusEnum.Failed, exception.Message);
                logger.LogError(exception, "Job {JobName} failed", jobTask.Job.Name);
            }
        }

        return jobTask;
    }

    private bool ProcessExecutionConditions(JobExecutionContext jobExecutionContext, JobTask jobTask)
    {
        jobTask.Status = new JobTaskStatus(JobTaskStatusEnum.Pending, "Checking execution conditions");

        var executionConditionResult = jobExecutionConditionService.CheckExecutionConditions(jobExecutionContext);

        if (!executionConditionResult.CanExecute)
        {
            jobTask.Status = new JobTaskStatus(JobTaskStatusEnum.Skipped, executionConditionResult.Message);
            logger.LogWarning("Job {JobName} skipped due to execution conditions: {Reason}", jobTask.Job.Name, executionConditionResult.Message);
            return false;
        }

        return true;
    }

    private void ProcessExecutionPipeline(JobExecutionContext jobExecutionContext, JobTask jobTask)
    {
        jobTask.Status = new JobTaskStatus(JobTaskStatusEnum.Pending, "Execute execution pipeline");

        executionPipelineService.Execute(jobExecutionContext, () => ExecuteJob(jobExecutionContext, jobTask));
    }

    private void ExecuteJob(IJobExecutionContext executionContext, JobTask jobTask)
    {
        var job = jobTask.Job;

        jobTask.Status = new JobTaskStatus(JobTaskStatusEnum.Running, "Executing job");

        //TODO: Object instantiation should be handled by the DI container, not manually.
        //TODO: Method-Parameter binding should be handled by the DI container, not manually.
        //TODO: Execute MethodInfo.Invoke() asynchronously using Task.Run() to avoid blocking the calling thread.

        try
        {
            //TODO: Execute MethodInfo.Invoke() asynchronously using Task.Run() to avoid blocking the calling thread.

            jobTask.Status = new JobTaskStatus(JobTaskStatusEnum.Completed, "Job completed");
            logger.LogInformation("Job execution {JobName} completed successfully", jobTask.Job.Name);
        }
        catch (Exception ex)
        {
            jobTask.Status = new JobTaskStatus(JobTaskStatusEnum.Failed, ex.ToString());
            logger.LogError(ex, "Job execution {JobName} failed", jobTask.Job.Name);
        }


    }
}