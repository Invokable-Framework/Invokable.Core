using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Service
{
    /// <summary>Executes one job and produces its task result.</summary>
    public interface IJobTaskExecutionService
    {
        /// <summary>Executes a job synchronously and blocks until the lifecycle has completed.</summary>
        /// <param name="job">The job to execute.</param>
        /// <returns>The task containing status, result, timestamps, and duration metadata.</returns>
        IJobTask Execute(IJob job);

        /// <summary>Executes a job asynchronously through conditions, middleware, and target invocation.</summary>
        /// <param name="job">The job to execute.</param>
        /// <param name="cancellationToken">A token that can cancel the execution.</param>
        /// <returns>A task containing the final execution state.</returns>
        Task<IJobTask> ExecuteAsync(IJob job, CancellationToken cancellationToken = default);
    }
}
