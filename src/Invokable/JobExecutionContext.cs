using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using System;

namespace Invokable
{
    /// <summary>Default execution context supplied to a running job.</summary>
    public sealed class JobExecutionContext : IJobExecutionContext
    {
        private readonly IJobTask jobTask;

        /// <summary>Creates an execution context.</summary>
        public JobExecutionContext(IJobTask jobTask, IServiceProvider serviceProvider, DateTime signalDate, ILogger? logger = null)
        {
            this.jobTask = jobTask;
            JobTask = jobTask;
            ServiceProvider = serviceProvider;
            SignalDate = signalDate;
            Logger = logger ?? NullLogger.Instance;
        }

        /// <inheritdoc />
        public IJobTask JobTask { get; }

        /// <inheritdoc />
        public IServiceProvider ServiceProvider { get; }

        /// <inheritdoc />
        public DateTime SignalDate { get; }

        /// <inheritdoc />
        public ILogger Logger { get; }

        /// <inheritdoc />
        public string? State
        {
            get => jobTask is JobTask concrete ? concrete.State : null;
            set
            {
                if (jobTask is JobTask concrete)
                {
                    concrete.State = value;
                }
            }
        }

        /// <inheritdoc />
        public Dictionary<object, object> Items { get; } = new();
    }
}
