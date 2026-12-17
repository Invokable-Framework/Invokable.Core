using System;
using System.Collections.Generic;
using System.Threading;

namespace Invokable.Service
{
    /// <summary>Admits job executions according to the concurrency limit and queue settings of a job.</summary>
    public interface IJobQueueService
    {
        /// <summary>Admits a job task for execution. Starts it immediately when a concurrency slot is free and queues it otherwise.</summary>
        /// <param name="job">The job whose execution is admitted.</param>
        /// <param name="jobTask">The job task that receives a slot or waits for one.</param>
        /// <param name="linkedCancellationSource">The linked cancellation source owned by the execution lifecycle.</param>
        /// <param name="startExecution">Starts the execution lifecycle of the job task.</param>
        /// <returns>The admission decision: the task was started, queued, or skipped.</returns>
        JobQueueAdmission Admit(IJob job, IJobTask jobTask, CancellationTokenSource linkedCancellationSource, Action startExecution);

        /// <summary>Reports the completion of an execution and starts the next queued job task of the same job, if any.</summary>
        /// <param name="job">The job whose execution has finished.</param>
        void OnExecutionCompleted(IJob job);

        /// <summary>Reads the job tasks that are waiting in the queue of a job, in arrival order.</summary>
        /// <param name="job">The job whose waiting executions are returned.</param>
        /// <returns>A snapshot of the waiting job tasks, or an empty collection when nothing is waiting.</returns>
        IReadOnlyCollection<IJobTask> ReadQueuedTasks(IJob job);

        /// <summary>Reads the number of job tasks that are waiting in the queue of a job.</summary>
        /// <param name="job">The job whose queue length is returned.</param>
        /// <returns>The number of waiting executions.</returns>
        int ReadQueueLength(IJob job);

        /// <summary>Reads the number of running executions of a job.</summary>
        /// <param name="job">The job whose running count is returned.</param>
        /// <returns>The number of executions that currently hold a concurrency slot.</returns>
        int ReadRunningCount(IJob job);
    }
}
