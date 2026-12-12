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
            Job = job;
        }

        public IJob Job { get; }

        public JobTaskStatus Status { get; internal set; } = JobTaskStatus.Pending;

        public object? Result { get; internal set; }
    }
}
