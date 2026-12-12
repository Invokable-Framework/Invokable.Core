namespace Invokable.Observability;

/// <summary>Describes a built-in lifecycle event for one job execution.</summary>
public sealed class JobExecutionEvent : IInvokableEvent
{
    /// <summary>Creates a lifecycle event.</summary>
    public JobExecutionEvent(JobExecutionEventType type, IJobExecutionContext context, Exception? exception = null, string? message = null)
    {
        Type = type;
        Context = context ?? throw new ArgumentNullException(nameof(context));
        Exception = exception;
        Message = message;
    }

    /// <summary>Gets the lifecycle event type.</summary>
    public JobExecutionEventType Type { get; }

    /// <summary>Gets the execution context.</summary>
    public IJobExecutionContext Context { get; }

    /// <summary>Gets the associated job task.</summary>
    public IJobTask JobTask => Context.JobTask;

    /// <summary>Gets the associated job.</summary>
    public IJob Job => Context.JobTask.Job;

    /// <summary>Gets the failure exception, if one exists.</summary>
    public Exception? Exception { get; }

    /// <summary>Gets the optional event message.</summary>
    public string? Message { get; }
}
