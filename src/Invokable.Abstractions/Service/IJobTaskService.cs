using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Service
{
    public interface IJobTaskService
    {
        IJobTask Execute(IJob job);

    Task<IJobTask> ExecuteAsync(IJob job, CancellationToken cancellationToken = default);
    }
}
