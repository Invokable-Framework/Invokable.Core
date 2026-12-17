namespace Invokable.Observability;

/// <summary>Describes a built-in lifecycle event for one job execution.</summary>
public sealed class JobExecutionEvent : IInvokableEvent
{
    /// <summary>Creates a lifecycle event.</summary>
    public JobExecutionEvent(JobExecutionEventType type, IJobExecutionContext context, Exception? exception = null, string? message = null)
    {
        Type = type;
        Context = context ?? throw new ArgumentNullException(nameof(context));
        JobTask = context.JobTask;
        Job = context.JobTask.Job;
        Exception = exception;
        Message = message;
    }

    /// <summary>Creates a pre-lifecycle event for a job task that has no execution context yet, for example when it is queued or skipped at admission.</summary>
    public JobExecutionEvent(JobExecutionEventType type, IJobTask jobTask, string? message = null)
    {
        Type = type;
        Context = null;
        JobTask = jobTask ?? throw new ArgumentNullException(nameof(jobTask));
        Job = jobTask.Job;
        Exception = null;
        Message = message;
    }

    /// <summary>Gets the lifecycle event type.</summary>
    public JobExecutionEventType Type { get; }

    /// <summary>Gets the execution context; <see langword="null"/> for events raised before the execution context exists.</summary>
    public IJobExecutionContext? Context { get; }

    /// <summary>Gets the associated job task.</summary>
    public IJobTask JobTask { get; }

    /// <summary>Gets the associated job.</summary>
    public IJob Job { get; }

    /// <summary>Gets the failure exception, if one exists.</summary>
    public Exception? Exception { get; }

    /// <summary>Gets the optional event message.</summary>
    public string? Message { get; }
}
