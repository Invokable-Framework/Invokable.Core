namespace Invokable.Observability;

/// <summary>Identifies a built-in job execution event.</summary>
public enum JobExecutionEventType
{
    /// <summary>The job task was recorded and is waiting to start.</summary>
    Queued,
    /// <summary>Execution started.</summary>
    Started,
    /// <summary>Execution completed.</summary>
    Completed,
    /// <summary>Execution failed.</summary>
    Failed,
    /// <summary>Execution was cancelled.</summary>
    Cancelled,
    /// <summary>Execution exceeded its configured timeout.</summary>
    TimedOut,
    /// <summary>Execution was skipped; it neither ran nor waited in a queue.</summary>
    Skipped,
    /// <summary>A pipeline stopped before the terminal invocation.</summary>
    PipelineStopped
}
