using Invokable.Service;
using System;
using System.Collections.Generic;
using System.Text;

namespace Invokable
{
    public class JobTask : IJobTask
    {
        public JobTask(IJob job, DateTime? signalDate = null)
        {
            JobTaskId = Guid.NewGuid();
            Job = job;
            SignalDate = signalDate ?? DateTime.UtcNow;
        }

        public Guid JobTaskId { get; }

        public IJob Job { get; }

        public DateTime SignalDate { get; }

        public DateTime? StartDate { get; internal set; }

        public DateTime? EndDate { get; internal set; }

        public TimeSpan? ExecutionDuration => StartDate.HasValue && EndDate.HasValue ? EndDate.Value - StartDate.Value : null;

        public TimeSpan? TotalDuration => EndDate.HasValue ? EndDate.Value - SignalDate : null;

        public JobTaskStatus Status { get; internal set; } = JobTaskStatus.Pending;

        public object? Result { get; internal set; }
    }
}
