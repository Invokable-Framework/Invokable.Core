namespace Invokable
{
    public sealed record JobTaskStatus(JobTaskStatusEnum Status, string Message )
    {
        public static readonly JobTaskStatus Pending = new JobTaskStatus(JobTaskStatusEnum.Pending, "Pending");
        public static readonly JobTaskStatus Running = new JobTaskStatus(JobTaskStatusEnum.Running, "Running");
        public static readonly JobTaskStatus Completed = new JobTaskStatus(JobTaskStatusEnum.Completed, "Completed");
        public static readonly JobTaskStatus Failed = new JobTaskStatus(JobTaskStatusEnum.Failed, "Failed");
        public static readonly JobTaskStatus Skipped = new JobTaskStatus(JobTaskStatusEnum.Skipped, "Skipped");
    }
}
