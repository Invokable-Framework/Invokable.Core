using Invokable.Factory;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;

namespace Invokable.Service
{
    public class JobTaskService : IJobTaskService
    {
        private readonly ILogger<JobTaskService> logger;
        private readonly IDictionary<IJob, List<IJobTask>> jobTasks = new Dictionary<IJob, List<IJobTask>>();

        public JobTaskService(ILogger<JobTaskService> logger)
        {
            this.logger = logger;
        }

        public IJobTask Execute(IJob job)
        {
            //TODO: JobTaskExecution einfügen
            var jobTask = new JobTask(); // NUR EIN PLATZHALTER

            if (!jobTasks.TryAdd(job, new List<IJobTask> { jobTask }))
            {
                jobTasks[job].Add(jobTask);
            }

            return jobTask;
        }
    }
}