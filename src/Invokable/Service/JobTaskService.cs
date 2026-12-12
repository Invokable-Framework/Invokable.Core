using Invokable.Factory;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Service
{
    public class JobTaskService : IJobTaskService
    {
        private readonly ILogger<JobTaskService> logger;
        private readonly IJobTaskExecutionService jobTaskExecutionService;
        private readonly IDictionary<IJob, List<IJobTask>> jobTasks = new Dictionary<IJob, List<IJobTask>>();

        public JobTaskService(ILogger<JobTaskService> logger, IJobTaskExecutionService jobTaskExecutionService)
        {
            this.logger = logger;
            this.jobTaskExecutionService = jobTaskExecutionService;
        }

        public IJobTask Execute(IJob job)
        {
            return jobTaskExecutionService.Execute(job);
        }

        public Task<IJobTask> ExecuteAsync(IJob job, CancellationToken cancellationToken = default)
        {
            return jobTaskExecutionService.ExecuteAsync(job, cancellationToken);
        }
    }
}