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
            var job = new Job(jobDescription.Id, jobDescription.TargetObject, jobDescription.TargetMethod)
            { 
                Name = jobDescription.Name,
                Features = jobDescription.Features
            };

            return job;
        }
    }
}
