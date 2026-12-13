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
        public JobTask(IJob job, DateTime? signalDate = null)
        {
            JobTaskId = Guid.NewGuid();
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

        private readonly object journalLock = new object();
        private readonly List<JobTaskJournalEntry> journal = new List<JobTaskJournalEntry>();

        /// <inheritdoc />
        public IReadOnlyList<JobTaskJournalEntry> Journal
        {
            get
            {
                lock (journalLock)
                {
                    return journal.ToArray();
                }
            }
        }

        /// <summary>Adds an entry to the journal of this job task.</summary>
        /// <param name="timestamp">The UTC time of the entry.</param>
        /// <param name="level">The log level of the entry.</param>
        /// <param name="message">The message of the entry.</param>
        internal void AddJournalEntry(DateTime timestamp, LogLevel level, string message)
        {
            lock (journalLock)
            {
                journal.Add(new JobTaskJournalEntry(timestamp, level, message));
            }
        }

        /// <summary>Gets the source that cancels this job task execution.</summary>
        internal CancellationTokenSource CancellationSource => cancellationSource;

        /// <summary>Gets the source that completes the execution task of this job task.</summary>
        internal TaskCompletionSource CompletionSource => completionSource;
    }
}
