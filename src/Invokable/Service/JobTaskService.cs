using Invokable.Exceptions;
using Invokable.Factory;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Service
{
    /// <summary>Default service for starting job task executions and recording their results.</summary>
    /// <remarks>Job tasks are recorded after their execution finished; failed, cancelled, and skipped executions are recorded as well.</remarks>
    public class JobTaskService : IJobTaskService
    {
        private readonly ILogger<JobTaskService> logger;
        private readonly IJobTaskExecutionService jobTaskExecutionService;
        private readonly object syncRoot = new object();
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
            var jobTask = jobTaskExecutionService.Execute(job);
            StoreJobTask(job, jobTask);
            return jobTask;
        }

        /// <inheritdoc />
        /// <param name="job">The job to execute asynchronously.</param>
        /// <param name="cancellationToken">A token that can cancel execution.</param>
        /// <returns>A task containing the execution result.</returns>
        public async Task<IJobTask> ExecuteAsync(IJob job, CancellationToken cancellationToken = default)
        {
            var jobTask = await jobTaskExecutionService.ExecuteAsync(job, cancellationToken);
            StoreJobTask(job, jobTask);
            return jobTask;
        }

        /// <inheritdoc />
        /// <param name="jobTaskId">The unique identifier of the job task.</param>
        /// <returns>The recorded job task.</returns>
        /// <exception cref="JobTaskNotFoundException">Thrown when no job task with the identifier is recorded.</exception>
        public IJobTask ReadTask(Guid jobTaskId)
        {
            var jobTask = FindTask(jobTaskId);

            if (jobTask is null)
            {
                throw new JobTaskNotFoundException(jobTaskId);
            }

            return jobTask;
        }

        /// <inheritdoc />
        /// <param name="jobTaskId">The unique identifier of the job task.</param>
        /// <returns>The recorded job task, or <see langword="null"/> when no job task with the identifier is recorded.</returns>
        public IJobTask? FindTask(Guid jobTaskId)
        {
            lock (syncRoot)
            {
                return jobTasks
                    .SelectMany(item => item.Value)
                    .FirstOrDefault(item => item.JobTaskId == jobTaskId);
            }
        }

        /// <inheritdoc />
        /// <param name="job">The job whose recorded tasks are returned.</param>
        /// <returns>A snapshot of the recorded job tasks, or an empty collection when nothing was recorded.</returns>
        public IReadOnlyCollection<IJobTask> ReadTasks(IJob job)
        {
            ArgumentNullException.ThrowIfNull(job);

            lock (syncRoot)
            {
                return jobTasks.TryGetValue(job, out var tasks)
                    ? tasks.ToArray()
                    : Array.Empty<IJobTask>();
            }
        }

        /// <inheritdoc />
        /// <returns>A snapshot of all recorded job tasks.</returns>
        public IReadOnlyCollection<IJobTask> ReadAllTasks()
        {
            lock (syncRoot)
            {
                return jobTasks
                    .SelectMany(item => item.Value)
                    .ToArray();
            }
        }

        private void StoreJobTask(IJob job, IJobTask jobTask)
        {
            lock (syncRoot)
            {
                if (!jobTasks.TryGetValue(job, out var tasks))
                {
                    tasks = new List<IJobTask>();
                    jobTasks.Add(job, tasks);
                }

                tasks.Add(jobTask);
            }
        }
    }
}
