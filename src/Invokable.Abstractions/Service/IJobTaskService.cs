using Invokable.Exceptions;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Service
{
    /// <summary>Delegates job execution to the task execution service and records every executed job task.</summary>
    public interface IJobTaskService
    {
        /// <summary>Executes a job synchronously.</summary>
        IJobTask Execute(IJob job, IReadOnlyDictionary<string, object?>? arguments = null);

        /// <summary>Signals execution of a job and returns immediately with the job task handle.</summary>
        /// <param name="job">The job to execute.</param>
        /// <param name="cancellationToken">A token that can cancel the execution.</param>
        /// <param name="arguments">Optional argument values for target-method parameters, keyed by parameter name.</param>
        /// <returns>A task completing with the job task handle. Execution continues in the background; the handle's <see cref="IJobTask.Task"/> completes when execution has finished.</returns>
        Task<IJobTask> ExecuteAsync(IJob job, CancellationToken cancellationToken = default, IReadOnlyDictionary<string, object?>? arguments = null);

        /// <summary>Requests cancellation of a pending or running job task.</summary>
        /// <param name="jobTask">The job task handle to cancel.</param>
        /// <returns><see langword="true"/> when cancellation was requested; <see langword="false"/> when the job task already finished, cancellation was already requested, or the job task was not created by Invokable.Core.</returns>
        bool Cancel(IJobTask jobTask);

        /// <summary>Requests cancellation of the job task and waits until it finished.</summary>
        /// <param name="jobTask">The job task handle to cancel and wait for.</param>
        /// <param name="cancellationToken">A token that can cancel the wait.</param>
        /// <returns>The finished job task.</returns>
        /// <exception cref="ArgumentException">Thrown when the job task was not created by Invokable.Core.</exception>
        Task<IJobTask> CancelWait(IJobTask jobTask, CancellationToken cancellationToken = default);

        /// <summary>Reads a recorded job task by its identifier.</summary>
        /// <param name="jobTaskId">The unique identifier of the job task.</param>
        /// <returns>The recorded job task.</returns>
        /// <exception cref="JobTaskNotFoundException">Thrown when no job task with the identifier is recorded.</exception>
        IJobTask ReadTask(Guid jobTaskId);

        /// <summary>Finds a recorded job task by its identifier.</summary>
        /// <param name="jobTaskId">The unique identifier of the job task.</param>
        /// <returns>The recorded job task, or <see langword="null"/> when no job task with the identifier is recorded.</returns>
        IJobTask? FindTask(Guid jobTaskId);

        /// <summary>Reads the job tasks recorded for a job, merged with the persisted history when a store is registered.</summary>
        /// <param name="job">The job whose recorded tasks are returned.</param>
        /// <returns>A snapshot of the recorded job tasks — cached and persisted, newest first — or an empty collection when nothing was recorded.</returns>
        Task<IReadOnlyCollection<IJobTask>> ReadTasksAsync(IJob job);

        /// <summary>Reads all recorded job tasks.</summary>
        /// <returns>A snapshot of all recorded job tasks.</returns>
        IReadOnlyCollection<IJobTask> ReadAllTasks();

        /// <summary>Removes all finished job tasks whose signal date is older than the supplied age from the cache.</summary>
        /// <param name="maxAge">The maximum age of a job task, measured from its signal date.</param>
        /// <returns>The number of job tasks that were removed.</returns>
        /// <remarks>Running and waiting executions are never removed. The journal buffers of removed tasks are discarded with them.</remarks>
        int RemoveTasksOlderThan(TimeSpan maxAge);
    }
}
