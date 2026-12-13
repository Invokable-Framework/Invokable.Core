using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace Invokable.Service
{
    /// <summary>Default service that keeps one FIFO queue per job and admits executions against the configured concurrency limit.</summary>
    /// <remarks>Executions waiting in the queue keep their signal state; they are started in arrival order when a slot becomes free. Executions that can neither start nor be queued are skipped.</remarks>
    public sealed class JobQueueService : IJobQueueService
    {
        private readonly object syncRoot = new object();
        private readonly Dictionary<IJob, JobQueueState> queues = new Dictionary<IJob, JobQueueState>(ReferenceEqualityComparer.Instance);

        /// <inheritdoc />
        /// <exception cref="InvalidOperationException">Thrown when the job has no concurrency limit configured.</exception>
        public JobQueueAdmission Admit(IJob job, IJobTask jobTask, CancellationTokenSource linkedCancellationSource, Action startExecution)
        {
            ArgumentNullException.ThrowIfNull(job);
            ArgumentNullException.ThrowIfNull(jobTask);
            ArgumentNullException.ThrowIfNull(linkedCancellationSource);
            ArgumentNullException.ThrowIfNull(startExecution);

            if (!job.MaxConcurrency.HasValue)
            {
                throw new InvalidOperationException($"The job '{job.Name}' has no concurrency limit configured; executions do not require queue admission.");
            }

            lock (syncRoot)
            {
                var state = GetOrAddState(job);

                if (state.RunningCount < job.MaxConcurrency.Value)
                {
                    state.RunningCount++;
                    startExecution();
                    return JobQueueAdmission.Started;
                }

                var maxQueueDepth = job.MaxQueueDepth;
                if (maxQueueDepth is null || (maxQueueDepth.Value > 0 && state.Waiting.Count >= maxQueueDepth.Value))
                {
                    return JobQueueAdmission.Skipped;
                }

                state.Waiting.Enqueue(new JobQueueEntry(jobTask, linkedCancellationSource, startExecution));
                return JobQueueAdmission.Queued;
            }
        }

        /// <inheritdoc />
        public void OnExecutionCompleted(IJob job)
        {
            ArgumentNullException.ThrowIfNull(job);

            lock (syncRoot)
            {
                if (!queues.TryGetValue(job, out var state))
                {
                    return;
                }

                state.RunningCount--;

                if (state.Waiting.Count == 0)
                {
                    return;
                }

                var entry = state.Waiting.Dequeue();
                state.RunningCount++;
                entry.StartExecution();
            }
        }

        /// <inheritdoc />
        public IReadOnlyCollection<IJobTask> ReadQueuedTasks(IJob job)
        {
            ArgumentNullException.ThrowIfNull(job);

            lock (syncRoot)
            {
                return queues.TryGetValue(job, out var state)
                    ? state.Waiting.Select(entry => entry.JobTask).ToArray()
                    : Array.Empty<IJobTask>();
            }
        }

        /// <inheritdoc />
        public int ReadQueueLength(IJob job)
        {
            ArgumentNullException.ThrowIfNull(job);

            lock (syncRoot)
            {
                return queues.TryGetValue(job, out var state) ? state.Waiting.Count : 0;
            }
        }

        /// <inheritdoc />
        public int ReadRunningCount(IJob job)
        {
            ArgumentNullException.ThrowIfNull(job);

            lock (syncRoot)
            {
                return queues.TryGetValue(job, out var state) ? state.RunningCount : 0;
            }
        }

        private JobQueueState GetOrAddState(IJob job)
        {
            if (!queues.TryGetValue(job, out var state))
            {
                state = new JobQueueState();
                queues.Add(job, state);
            }

            return state;
        }

        private sealed class JobQueueState
        {
            public int RunningCount { get; set; }

            public Queue<JobQueueEntry> Waiting { get; } = new Queue<JobQueueEntry>();
        }

        private sealed class JobQueueEntry
        {
            public JobQueueEntry(IJobTask jobTask, CancellationTokenSource linkedCancellationSource, Action startExecution)
            {
                JobTask = jobTask;
                LinkedCancellationSource = linkedCancellationSource;
                StartExecution = startExecution;
            }

            public IJobTask JobTask { get; }

            public CancellationTokenSource LinkedCancellationSource { get; }

            public Action StartExecution { get; }
        }
    }
}
