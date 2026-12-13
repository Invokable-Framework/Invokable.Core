namespace Invokable
{
    /// <summary>Lists the possible states of a job task.</summary>
    public enum JobTaskStatusEnum
    {
        /// <summary>The task is waiting to run.</summary>
        Pending,
        /// <summary>The target method is running.</summary>
        Running,
        /// <summary>The target method completed successfully.</summary>
        Completed,
        /// <summary>The task failed.</summary>
        Failed,
        /// <summary>Conditions or concurrency limits prevented execution.</summary>
        Skipped,
        /// <summary>Cancellation stopped execution.</summary>
        Cancelled,
        /// <summary>Execution exceeded its configured timeout.</summary>
        TimedOut
    }
}
