namespace Invokable.Service;

internal sealed class JobExecutionContextAccessor : IJobExecutionContextAccessor
{
    public IJobExecutionContext? Current { get; internal set; }
}