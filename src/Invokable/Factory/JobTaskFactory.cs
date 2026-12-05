using System;
using System.Collections.Generic;
using System.Text;

namespace Invokable.Factory
{
    public class JobTaskFactory : IJobTaskFactory
    {
        public IJobTask CreateJobTask(IJob job)
        {
            var jobTask = new JobTask(job);

            return jobTask;
        }
    }
}
