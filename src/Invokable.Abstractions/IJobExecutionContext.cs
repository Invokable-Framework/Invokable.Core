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

        /// <summary>Gets mutable state shared by extension components during this execution.</summary>
        Dictionary<object, object> Items { get; }
    }
}
