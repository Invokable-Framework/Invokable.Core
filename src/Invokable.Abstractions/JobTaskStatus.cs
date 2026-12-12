namespace Invokable
{
    /// <summary>Describes the current state and message of a job task.</summary>
    public sealed record JobTaskStatus(JobTaskStatusEnum Status, string Message )
    {
        /// <summary>Represents a task that has not started running.</summary>
        public static readonly JobTaskStatus Pending = new JobTaskStatus(JobTaskStatusEnum.Pending, "Pending");
        /// <summary>Represents a task whose target method is running.</summary>
        public static readonly JobTaskStatus Running = new JobTaskStatus(JobTaskStatusEnum.Running, "Running");
        /// <summary>Represents successful completion.</summary>
        public static readonly JobTaskStatus Completed = new JobTaskStatus(JobTaskStatusEnum.Completed, "Completed");
        /// <summary>Represents completion caused by an error.</summary>
        public static readonly JobTaskStatus Failed = new JobTaskStatus(JobTaskStatusEnum.Failed, "Failed");
        /// <summary>Represents a job rejected by execution conditions.</summary>
        public static readonly JobTaskStatus Skipped = new JobTaskStatus(JobTaskStatusEnum.Skipped, "Skipped");
    }
}
