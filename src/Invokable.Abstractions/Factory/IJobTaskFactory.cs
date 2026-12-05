using System;
using System.Collections.Generic;
using System.Text;

namespace Invokable.Factory
{
    public interface IJobTaskFactory
    {
        IJobTask CreateJobTask(IJob job);
    }
}
