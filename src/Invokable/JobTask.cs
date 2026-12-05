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
    }
}
