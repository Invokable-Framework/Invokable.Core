namespace Invokable.Service;

public interface IJobExecutionContextAccessor
{
    IJobExecutionContext? Current { get; }
}