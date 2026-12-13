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

        /// <summary>Signals execution of a job and returns immediately with the job task handle.</summary>
        /// <param name="job">The job to execute.</param>
        /// <param name="cancellationToken">A token that can cancel the execution.</param>
        /// <returns>A task completing with the job task handle. Execution continues in the background; the handle's <see cref="IJobTask.Task"/> completes when the lifecycle has finished.</returns>
        Task<IJobTask> ExecuteAsync(IJob job, CancellationToken cancellationToken = default);
    }
}
