using Invokable.Service;
using System;
using System.Collections.Generic;
using System.Text;

namespace Invokable
{
    /// <summary>Default execution result for an Invokable job.</summary>
    public class JobTask : IJobTask
    {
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
    }
}
