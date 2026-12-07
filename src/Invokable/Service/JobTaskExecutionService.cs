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

    public JobTaskExecutionService(ILogger<JobTaskExecutionService> logger, IServiceScopeFactory serviceScopeFactory, IJobExecutionConditionService jobExecutionConditionService)
    {
        this.logger = logger;
        this.serviceScopeFactory = serviceScopeFactory;
        this.jobExecutionConditionService = jobExecutionConditionService;
    }

    public IJobTask Execute(IJob job)
    {
        var jobTask = new JobTask(job);

        using (var serviceScope = serviceScopeFactory.CreateScope())
        {
            var scopedServiceProvider = serviceScope.ServiceProvider;
            var jobExecutionContext = new JobExecutionContext(
                jobTask,
                scopedServiceProvider,
                DateTime.UtcNow);
            var contextAccessor = scopedServiceProvider.GetRequiredService<JobExecutionContextAccessor>();
            contextAccessor.Current = jobExecutionContext;

            if (!ProcessExecutionConditions(jobExecutionContext, jobTask))
            {
                return jobTask;
            }

            ProcessExecutionPipeline(jobExecutionContext);

            ExecuteJob(jobExecutionContext);
        }

        return jobTask;
    }

    private bool ProcessExecutionConditions(JobExecutionContext jobExecutionContext, JobTask jobTask)
    {
        jobTask.Status = new JobTaskStatus(JobTaskStatusEnum.Pending, "Checking execution conditions...");

        var executionConditionResult = jobExecutionConditionService.CheckExecutionConditions(jobExecutionContext);

        if (!executionConditionResult.CanExecute)
        {
            jobTask.Status = new JobTaskStatus(JobTaskStatusEnum.Skipped, executionConditionResult.Message);
            logger.LogWarning("Job {JobName} skipped due to execution conditions: {Reason}", jobTask.Job.Name, executionConditionResult.Message);
            return false;
        }

        return true;
    }

    private void ProcessExecutionPipeline(JobExecutionContext jobExecutionContext)
    {

    }

    private void ExecuteJob(JobExecutionContext jobExecutionContext)
    {

    }
}