using System;
namespace Invokable
{
    /// <summary>Provides services and per-execution state to a running job.</summary>
    public interface IJobExecutionContext
    {
        /// <summary>Gets the task associated with this execution.</summary>
        IJobTask JobTask { get; }

        /// <summary>Gets the scoped service provider for this execution.</summary>
        IServiceProvider ServiceProvider { get; }

        /// <summary>Gets the UTC signal time of the associated job task.</summary>
        DateTime SignalDate { get; }

        /// <summary>Gets the logger of this execution; every entry is recorded in the journal of the job task.</summary>
        Microsoft.Extensions.Logging.ILogger Logger { get; }

        /// <summary>Gets or sets the state of the running execution; the value is carried on the job task (for example for dashboards).</summary>
        string? State { get; set; }

        /// <summary>Gets mutable state shared by extension components during this execution.</summary>
        Dictionary<object, object> Items { get; }
    }
}
