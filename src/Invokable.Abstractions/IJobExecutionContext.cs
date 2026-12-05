using System;
namespace Invokable
{
    public interface IJobExecutionContext
    {
        IJobTask JobTask { get; }

        DateTime SignalDate { get; }
    }
}
