using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Invokable.Configuration;

namespace Invokable
{
    /// <summary>Describes a method that can be executed by Invokable.Core.</summary>
    public interface IJob
    {
        /// <summary>Gets the stable identifier of the job definition.</summary>
        string Id { get; }

        /// <summary>Gets the explicitly supplied target object, if one exists.</summary>
        object? TargetObject { get; }

        /// <summary>Gets the lifetime used when Invokable.Core creates the target object.</summary>
        TargetObjectLifetime TargetObjectLifetime { get; }

        /// <summary>Gets the reflected method that is invoked for this job.</summary>
        MethodInfo TargetMethod { get; }

        /// <summary>Gets the display name used in status messages and logs.</summary>
        string Name { get; }

        /// <summary>Gets the default argument values for target-method parameters that are not supplied per execution.</summary>
        IReadOnlyDictionary<string, object?> DefaultArguments { get; }

        /// <summary>Gets the maximum number of parallel executions of the job; <see langword="null"/> means unlimited.</summary>
        int? MaxConcurrency { get; }

        /// <summary>Gets the maximum number of waiting executions; <see langword="null"/> means no queue, <c>0</c> means unbounded.</summary>
        int? MaxQueueDepth { get; }

        /// <summary>Gets the maximum duration of an execution; <see langword="null"/> means unlimited.</summary>
        TimeSpan? Timeout { get; }

        /// <summary>Gets whether the job accepts executions; a disabled job skips every execution until it is enabled again.</summary>
        bool Enabled { get; }

        /// <summary>Gets the kind of logger the job uses; the default logs only into the journal of the job task.</summary>
        Configuration.JobLoggerKind LoggerKind { get; }

        /// <summary>Gets the custom logger of the job; only set for <see cref="Configuration.JobLoggerKind.Custom"/>.</summary>
        Microsoft.Extensions.Logging.ILogger? Logger { get; }
    }
}