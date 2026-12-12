using Invokable.Factory;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Service
{
    /// <summary>Default service for starting job task executions.</summary>
    public class JobTaskService : IJobTaskService
    {
        private readonly ILogger<JobTaskService> logger;
        private readonly IJobTaskExecutionService jobTaskExecutionService;
        private readonly IDictionary<IJob, List<IJobTask>> jobTasks = new Dictionary<IJob, List<IJobTask>>();

        /// <summary>Creates a job task service.</summary>
        /// <param name="logger">The logger used by the service.</param>
        /// <param name="jobTaskExecutionService">The service that performs the actual execution.</param>
        public JobTaskService(ILogger<JobTaskService> logger, IJobTaskExecutionService jobTaskExecutionService)
        {
            this.logger = logger;
            this.jobTaskExecutionService = jobTaskExecutionService;
        }

        /// <inheritdoc />
        /// <param name="job">The job to execute synchronously.</param>
        /// <returns>The final job task.</returns>
        public IJobTask Execute(IJob job)
        {
            return jobTaskExecutionService.Execute(job);
        }

        /// <inheritdoc />
        /// <param name="job">The job to execute asynchronously.</param>
        /// <param name="cancellationToken">A token that can cancel execution.</param>
        /// <returns>A task containing the execution result.</returns>
        public Task<IJobTask> ExecuteAsync(IJob job, CancellationToken cancellationToken = default)
        {
            return jobTaskExecutionService.ExecuteAsync(job, cancellationToken);
        }
    }
}