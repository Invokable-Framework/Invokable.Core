using Invokable.Service;
using System;
using System.Collections.Generic;
using System.Text;

namespace Invokable
{
    public class JobTask : IJobTask
    {
        public JobTask(IJob job)
        {
            JobTaskId = Guid.NewGuid();
            Job = job;
        }

        public Guid JobTaskId { get; }

        public IJob Job { get; }

        public JobTaskStatus Status { get; internal set; } = JobTaskStatus.Pending;

        public object? Result { get; internal set; }
    }
}
