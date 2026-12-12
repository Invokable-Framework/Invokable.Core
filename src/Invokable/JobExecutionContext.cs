using System;
namespace Invokable
{
    public sealed class JobExecutionContext : IJobExecutionContext
    {
        public JobExecutionContext(IJobTask jobTask, IServiceProvider serviceProvider, DateTime signalDate)
        {
            JobTask = jobTask;
            ServiceProvider = serviceProvider;
            SignalDate = signalDate;
        }

        public IJobTask JobTask { get; }

        public IServiceProvider ServiceProvider { get; }

        public DateTime SignalDate { get; }

        public Dictionary<object, object> Items { get; } = new();
    }
}
