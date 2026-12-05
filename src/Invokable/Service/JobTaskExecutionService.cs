using Invokable.Factory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;

namespace Invokable.Service
{
    public class JobTaskExecutionService : IJobTaskExecutionService
    {
        private readonly ILogger<JobTaskExecutionService> logger;
        private readonly IServiceScopeFactory serviceScopeFactory;

        public JobTaskExecutionService(ILogger<JobTaskExecutionService> logger, IServiceScopeFactory serviceScopeFactory)
        {
            this.logger = logger;
            this.serviceScopeFactory = serviceScopeFactory;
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

                ProcessExecutionConditions(jobExecutionContext);

                ProcessExecutionPipeline(jobExecutionContext);

                ExecuteJob(jobExecutionContext);
            }

            return jobTask;
        }

        private void ProcessExecutionConditions(JobExecutionContext jobExecutionContext)
        {

        }

        private void ProcessExecutionPipeline(JobExecutionContext jobExecutionContext)
        {

        }

        private void ExecuteJob(JobExecutionContext jobExecutionContext)
        {

        }
    }
}
