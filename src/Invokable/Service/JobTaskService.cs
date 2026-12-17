using Invokable.Exceptions;
using Invokable.Factory;
using Invokable.Observability;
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
    /// <remarks>Job tasks are recorded at signal time and updated live while the execution runs in the background.</remarks>
    public class JobTaskService : IJobTaskService
    {
        private readonly ILogger<JobTaskService> logger;
        private readonly IJobTaskExecutionService jobTaskExecutionService;
        private readonly IInvokableEventPublisher? eventPublisher;
        private readonly object syncRoot = new object();
        private readonly IDictionary<IJob, List<IJobTask>> jobTasks = new Dictionary<IJob, List<IJobTask>>();

        /// <summary>Creates a job task service.</summary>
        /// <param name="logger">The logger used by the service.</param>
        /// <param name="jobTaskExecutionService">The service that performs the actual execution.</param>
        /// <param name="eventPublisher">Optional publisher for the queued event raised when a recorded task waits for its start.</param>
        public JobTaskService(ILogger<JobTaskService> logger, IJobTaskExecutionService jobTaskExecutionService, IInvokableEventPublisher? eventPublisher = null)
        {
            this.logger = logger;
            this.jobTaskExecutionService = jobTaskExecutionService;
            this.eventPublisher = eventPublisher;
        }

        /// <inheritdoc />
        /// <param name="job">The job to execute synchronously.</param>
        /// <param name="arguments">Optional argument values for target-method parameters, keyed by parameter name.</param>
        /// <returns>The final job task.</returns>
        public IJobTask Execute(IJob job, IReadOnlyDictionary<string, object?>? arguments = null)
        {
            var jobTask = jobTaskExecutionService.Execute(job, arguments);
            StoreJobTask(job, jobTask);
            PublishQueuedEvent(jobTask);
            return jobTask;
        }

        /// <inheritdoc />
        /// <param name="job">The job to execute.</param>
        /// <param name="cancellationToken">A token that can cancel execution.</param>
        /// <param name="arguments">Optional argument values for target-method parameters, keyed by parameter name.</param>
        /// <returns>A task completing with the job task handle while execution continues in the background.</returns>
        public async Task<IJobTask> ExecuteAsync(IJob job, CancellationToken cancellationToken = default, IReadOnlyDictionary<string, object?>? arguments = null)
        {
            var jobTask = await jobTaskExecutionService.ExecuteAsync(job, cancellationToken, arguments);
            StoreJobTask(job, jobTask);
            PublishQueuedEvent(jobTask);
            return jobTask;
        }

        /// <inheritdoc />
        /// <param name="jobTask">The job task handle to cancel.</param>
        /// <returns><see langword="true"/> when cancellation was requested; <see langword="false"/> when the job task already finished, cancellation was already requested, or the job task was not created by Invokable.Core.</returns>
        public bool Cancel(IJobTask jobTask)
        {
            ArgumentNullException.ThrowIfNull(jobTask);

            if (jobTask is not JobTask typedJobTask
                || IsFinished(typedJobTask.Status.Status)
                || typedJobTask.CancellationSource.IsCancellationRequested)
            {
                return false;
            }

            typedJobTask.CancellationSource.Cancel();
            return true;
        }

        /// <inheritdoc />
        /// <param name="jobTask">The job task handle to cancel and wait for.</param>
        /// <param name="cancellationToken">A token that can cancel the wait.</param>
        /// <returns>The finished job task.</returns>
        /// <exception cref="ArgumentException">Thrown when the job task was not created by Invokable.Core.</exception>
        public async Task<IJobTask> CancelWait(IJobTask jobTask, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(jobTask);

            if (jobTask is not JobTask typedJobTask)
            {
                throw new ArgumentException("The job task must be created by Invokable.Core.", nameof(jobTask));
            }

            Cancel(typedJobTask);
            await typedJobTask.CompletionSource.Task.WaitAsync(cancellationToken);
            return typedJobTask;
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

        /// <summary>Publishes the queued event for a recorded job task that is waiting for its start; tasks that already ran synchronously or were skipped emit nothing.</summary>
        /// <param name="jobTask">The recorded job task.</param>
        private void PublishQueuedEvent(IJobTask jobTask)
        {
            if (eventPublisher is null || jobTask.Status.Status != JobTaskStatusEnum.Pending)
            {
                return;
            }

            _ = PublishQueuedEventAsync(jobTask);
        }

        private async Task PublishQueuedEventAsync(IJobTask jobTask)
        {
            try
            {
                await eventPublisher!.PublishAsync(new JobExecutionEvent(JobExecutionEventType.Queued, jobTask), CancellationToken.None);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Publishing the queued event of job task {JobTaskId} failed.", jobTask.JobTaskId);
            }
        }

        private static bool IsFinished(JobTaskStatusEnum status)
        {
            return status is JobTaskStatusEnum.Completed
                or JobTaskStatusEnum.Failed
                or JobTaskStatusEnum.Skipped
                or JobTaskStatusEnum.Cancelled;
        }
    }
}
