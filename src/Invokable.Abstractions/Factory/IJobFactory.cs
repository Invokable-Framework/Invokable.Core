using Invokable.Configuration;
using System;
using System.Collections.Generic;
using System.Text;

namespace Invokable.Factory
{
    /// <summary>Creates runtime jobs from configured descriptions.</summary>
    public interface IJobFactory
    {
        /// <summary>Creates a job from a description.</summary>
        IJob CreateJob(JobDescription jobDescription);
    }
}
