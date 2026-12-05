using System;
using System.Collections.Generic;
using System.Text;

namespace Invokable.Service
{
    public interface IJobTaskService
    {
        IJobTask Execute(IJob job);
    }
}
