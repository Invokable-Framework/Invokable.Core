namespace Invokable.Service
{
    /// <summary>Describes the decision of the queue service for a signalled job execution.</summary>
    public enum JobQueueAdmission
    {
        /// <summary>The execution received a concurrency slot and was started.</summary>
        Started,
        /// <summary>The execution waits in the queue of the job for a free slot.</summary>
        Queued,
        /// <summary>The execution was skipped because no slot was free and no queue slot was available.</summary>
        Skipped
    }
}
