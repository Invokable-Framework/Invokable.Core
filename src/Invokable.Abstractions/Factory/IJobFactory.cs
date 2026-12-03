using Invokable.Configuration;
using System;
using System.Collections.Generic;
using System.Text;

namespace Invokable.Factory
{
    public interface IJobFactory
    {
        IJob CreateJob(JobDescription jobDescription);
    }
}
