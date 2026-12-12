using System;
namespace Invokable
{
    public interface IJobExecutionContext
    {
        IJobTask JobTask { get; }

    IServiceProvider ServiceProvider { get; }

        DateTime SignalDate { get; }

        Dictionary<object, object> Items { get; }
    }
}
