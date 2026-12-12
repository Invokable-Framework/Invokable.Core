using System;
namespace Invokable
{
    /// <summary>Default execution context supplied to a running job.</summary>
    public sealed class JobExecutionContext : IJobExecutionContext
    {
        /// <summary>Creates an execution context.</summary>
        public JobExecutionContext(IJobTask jobTask, IServiceProvider serviceProvider, DateTime signalDate)
        {
            JobTask = jobTask;
            ServiceProvider = serviceProvider;
            SignalDate = signalDate;
        }

        /// <inheritdoc />
        public IJobTask JobTask { get; }

        /// <inheritdoc />
        public IServiceProvider ServiceProvider { get; }

        /// <inheritdoc />
        public DateTime SignalDate { get; }

        /// <inheritdoc />
        public Dictionary<object, object> Items { get; } = new();
    }
}
