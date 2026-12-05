using System;
using System.Collections.Generic;
using System.Text;

namespace Invokable.Service
{
    public interface IJobTaskExecutionService
    {
        IJobTask Execute(IJob job);
    }
}
