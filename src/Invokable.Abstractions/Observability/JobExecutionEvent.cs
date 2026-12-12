namespace Invokable.Observability;

public sealed class JobExecutionEvent : IInvokableEvent
{
    public JobExecutionEvent(JobExecutionEventType type, IJobExecutionContext context, Exception? exception = null, string? message = null)
    {
        Type = type;
        Context = context ?? throw new ArgumentNullException(nameof(context));
        Exception = exception;
        Message = message;
    }

    public JobExecutionEventType Type { get; }

    public IJobExecutionContext Context { get; }

    public IJobTask JobTask => Context.JobTask;

    public IJob Job => Context.JobTask.Job;

    public Exception? Exception { get; }

    public string? Message { get; }
}
