using Invokable.Configuration;
using System;
using System.Collections.Generic;
using System.Text;

namespace Invokable.Factory
{
    public class JobFactory : IJobFactory
    {
        public IJob CreateJob(JobDescription jobDescription)
        {
            var job = new Job()
            {
                Id = jobDescription.Id,
                TargetObject = jobDescription.TargetObject,
                TargetMethod = jobDescription.TargetMethod,
            };

            return job;
        }
    }
}
