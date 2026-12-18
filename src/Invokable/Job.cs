using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Invokable.Configuration;

namespace Invokable
{
    /// <summary>Runtime representation of a configured job.</summary>
    public sealed record Job(string Id, object? TargetObject, MethodInfo TargetMethod, TargetObjectLifetime TargetObjectLifetime = TargetObjectLifetime.Scoped) : IJob
    {
        /// <summary>Gets the display name of the job.</summary>
        public string Name { get; internal set; } = Id;

        /// <summary>Gets the default argument values for target-method parameters that are not supplied per execution.</summary>
        public IReadOnlyDictionary<string, object?> DefaultArguments { get; internal set; } = new Dictionary<string, object?>();

        /// <summary>Gets the maximum number of parallel executions of the job; <see langword="null"/> means unlimited.</summary>
        public int? MaxConcurrency { get; internal set; }

        /// <summary>Gets the maximum number of waiting executions; <see langword="null"/> means no queue, <c>0</c> means unbounded.</summary>
        public int? MaxQueueDepth { get; internal set; }

        /// <summary>Gets the maximum duration of an execution; <see langword="null"/> means unlimited.</summary>
        public TimeSpan? Timeout { get; internal set; }

        /// <summary>Gets whether the job accepts executions; a disabled job skips every execution until it is enabled again.</summary>
        public bool Enabled { get; internal set; } = true;

        /// <summary>Gets the kind of logger the job uses; the default logs only into the journal of the job task.</summary>
        public Configuration.JobLoggerKind LoggerKind { get; internal set; } = Configuration.JobLoggerKind.Null;

        /// <summary>Gets the custom logger of the job; only set for <see cref="Configuration.JobLoggerKind.Custom"/>.</summary>
        public Microsoft.Extensions.Logging.ILogger? Logger { get; internal set; }
    }
}
