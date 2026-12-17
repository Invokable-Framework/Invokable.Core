using Invokable.Configuration;
using Invokable.Exceptions;
using Invokable.Factory;
using Invokable.Observability;
using Invokable.Storages;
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
        private readonly IJobTaskJournalService? journalService;
        private readonly JobTaskCacheOptions jobTaskCacheOptions;
        private readonly IJobTaskStore? taskStore;
        private readonly JobTaskFactory jobTaskFactory;
        private readonly object syncRoot = new object();
        private readonly IDictionary<IJob, List<IJobTask>> jobTasks = new Dictionary<IJob, List<IJobTask>>();

        /// <summary>Creates a job task service.</summary>
        /// <param name="logger">The logger used by the service.</param>
        /// <param name="jobTaskExecutionService">The service that performs the actual execution.</param>
        /// <param name="eventPublisher">Optional publisher for the queued event raised when a recorded task waits for its start.</param>
        /// <param name="journalService">Optional journal service whose cached buffers are discarded together with evicted job tasks.</param>
        /// <param name="jobTaskCacheOptions">Optional cache options; without a limit the job task cache is unlimited.</param>
        /// <param name="taskStore">Optional store whose persisted tasks are merged into the reads of the service.</param>
        /// <param name="jobTaskFactory">Optional factory mapping between live job tasks and persistable records.</param>
        public JobTaskService(ILogger<JobTaskService> logger, IJobTaskExecutionService jobTaskExecutionService, IInvokableEventPublisher? eventPublisher = null, IJobTaskJournalService? journalService = null, JobTaskCacheOptions? jobTaskCacheOptions = null, IJobTaskStore? taskStore = null, JobTaskFactory? jobTaskFactory = null)
        {
            this.logger = logger;
            this.jobTaskExecutionService = jobTaskExecutionService;
            this.eventPublisher = eventPublisher;
            this.journalService = journalService;
            this.jobTaskCacheOptions = jobTaskCacheOptions ?? new JobTaskCacheOptions();
            this.taskStore = taskStore;
            this.jobTaskFactory = jobTaskFactory ?? new JobTaskFactory();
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
        /// <returns>A snapshot of the recorded job tasks — cached and persisted, newest first — or an empty collection when nothing was recorded.</returns>
        public Task<IReadOnlyCollection<IJobTask>> ReadTasksAsync(IJob job)
        {
            ArgumentNullException.ThrowIfNull(job);

            return ReadTasksAsyncCore(job);
        }

        private async Task<IReadOnlyCollection<IJobTask>> ReadTasksAsyncCore(IJob job)
        {
            List<IJobTask> cached;
            lock (syncRoot)
            {
                cached = jobTasks.TryGetValue(job, out var tasks)
                    ? tasks.ToList()
                    : new List<IJobTask>();
            }

            if (taskStore is null)
            {
                return cached;
            }

            var cachedIds = cached.Select(task => task.JobTaskId).ToHashSet();
            var persisted = await taskStore.ReadByJobAsync(job.Id);
            var merged = cached
                .Concat(persisted
                    .Where(record => !cachedIds.Contains(record.JobTaskId))
                    .Select(record => (IJobTask)jobTaskFactory.CreatePersisted(job, record)));

            return merged
                .OrderByDescending(task => task.SignalDate)
                .ToArray();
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
                EvictExpiredLocked();
                EvictBeyondCacheLimitLocked();
            }
        }

        /// <inheritdoc />
        /// <param name="maxAge">The maximum age of a job task, measured from its signal date.</param>
        /// <returns>The number of job tasks that were removed.</returns>
        /// <remarks>Running and waiting executions are never removed. The journal buffers of removed tasks are discarded with them.</remarks>
        public int RemoveTasksOlderThan(TimeSpan maxAge)
        {
            if (maxAge < TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(maxAge));
            }

            var cutoff = DateTime.UtcNow - maxAge;

            lock (syncRoot)
            {
                return EvictLocked(cutoff, null);
            }
        }

        /// <summary>Removes finished job tasks that are older than the configured retention span; running and waiting executions are never removed.</summary>
        /// <remarks>Must be called while holding <see cref="syncRoot"/>. The removal runs whenever new executions are recorded; to remove aged tasks without new executions, call <see cref="RemoveTasksOlderThan"/> periodically from the host application.</remarks>
        private void EvictExpiredLocked()
        {
            var retention = jobTaskCacheOptions.RemoveTasksAfter;
            if (!retention.HasValue)
            {
                return;
            }

            EvictLocked(DateTime.UtcNow - retention.Value, null);
        }

        /// <summary>Evicts the oldest finished job tasks while the cache exceeds its configured limit; running and waiting executions are never evicted.</summary>
        /// <remarks>Must be called while holding <see cref="syncRoot"/>.</remarks>
        private void EvictBeyondCacheLimitLocked()
        {
            var max = jobTaskCacheOptions.MaxJobTaskCache;
            if (!max.HasValue)
            {
                return;
            }

            var total = 0;
            foreach (var tasks in jobTasks.Values)
            {
                total += tasks.Count;
            }

            var remaining = total - max.Value;
            if (remaining <= 0)
            {
                return;
            }

            EvictLocked(DateTime.MaxValue, remaining);
        }

        /// <summary>Removes finished job tasks with a signal date before the cutoff, oldest first, at most <paramref name="maxCount"/> of them; running and waiting executions are never removed.</summary>
        /// <param name="cutoff">The signal date before which finished job tasks are removed.</param>
        /// <param name="maxCount">The maximum number of tasks to remove, or <see langword="null"/> for no limit.</param>
        /// <returns>The number of job tasks that were removed.</returns>
        /// <remarks>Must be called while holding <see cref="syncRoot"/>. The journal buffer of a removed task is discarded with it.</remarks>
        private int EvictLocked(DateTime cutoff, int? maxCount)
        {
            var evictable = jobTasks
                .SelectMany(entry => entry.Value.Select(task => (Job: entry.Key, Task: task)))
                .Where(entry => IsEvictable(entry.Task.Status.Status) && entry.Task.SignalDate < cutoff)
                .OrderBy(entry => entry.Task.SignalDate)
                .ToArray();

            var removed = 0;
            foreach (var entry in evictable)
            {
                if (maxCount.HasValue && removed >= maxCount.Value)
                {
                    break;
                }

                jobTasks[entry.Job].Remove(entry.Task);
                removed++;
                journalService?.Discard(entry.Task.JobTaskId);
            }

            return removed;
        }

        /// <summary>Gets a value indicating whether a job task with the supplied status may be evicted from the cache.</summary>
        /// <param name="status">The status of the job task.</param>
        /// <returns><see langword="true"/> when the task is finished; running and waiting tasks are never evicted.</returns>
        private static bool IsEvictable(JobTaskStatusEnum status)
        {
            return status is not (JobTaskStatusEnum.Pending or JobTaskStatusEnum.Running);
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
