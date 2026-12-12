using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Service
{
    /// <summary>Delegates job execution to the task execution service.</summary>
    public interface IJobTaskService
    {
        /// <summary>Executes a job synchronously.</summary>
        IJobTask Execute(IJob job);

        /// <summary>Executes a job asynchronously.</summary>
        Task<IJobTask> ExecuteAsync(IJob job, CancellationToken cancellationToken = default);
    }
}
