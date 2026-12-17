using Invokable.Service;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable
{
    /// <summary>Default execution record for an Invokable job; created and updated by the job task execution service.</summary>
    internal class JobTask : IJobTask
    {
        private readonly CancellationTokenSource cancellationSource = new CancellationTokenSource();
        private readonly TaskCompletionSource completionSource = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Creates a task for a job.</summary>
        /// <param name="job">The job being executed.</param>
        /// <param name="signalDate">The UTC time at which execution was requested; defaults to now.</param>
        /// <param name="jobTaskId">The unique identifier of the task; defaults to a new identifier. Used when a persisted task is recreated from a store.</param>
        public JobTask(IJob job, DateTime? signalDate = null, Guid? jobTaskId = null)
        {
            JobTaskId = jobTaskId ?? Guid.NewGuid();
            Job = job;
            SignalDate = signalDate ?? DateTime.UtcNow;
        }

        /// <inheritdoc />
        public Guid JobTaskId { get; }

        /// <inheritdoc />
        public IJob Job { get; }

        /// <inheritdoc />
        public DateTime SignalDate { get; }

        /// <inheritdoc />
        public DateTime? StartDate { get; internal set; }

        /// <inheritdoc />
        public DateTime? EndDate { get; internal set; }

        /// <inheritdoc />
        public TimeSpan? ExecutionDuration => StartDate.HasValue && EndDate.HasValue
            ? EndDate.Value - StartDate.Value
            : null;

        /// <inheritdoc />
        public TimeSpan? TotalDuration => EndDate.HasValue
            ? EndDate.Value - SignalDate
            : null;

        /// <inheritdoc />
        public JobTaskStatus Status { get; internal set; } = JobTaskStatus.Pending;

        /// <inheritdoc />
        public object? Result { get; internal set; }

        /// <inheritdoc />
        public string? State { get; internal set; }

        /// <inheritdoc />
        public Task Task => completionSource.Task;

        /// <inheritdoc />
        public CancellationToken CancellationToken { get; internal set; }

        /// <inheritdoc />
        public IReadOnlyDictionary<string, object?> Arguments { get; internal set; } = new Dictionary<string, object?>();

        /// <summary>Gets the source that cancels this job task execution.</summary>
        internal CancellationTokenSource CancellationSource => cancellationSource;

        /// <summary>Gets the source that completes the execution task of this job task.</summary>
        internal TaskCompletionSource CompletionSource => completionSource;
    }
}
