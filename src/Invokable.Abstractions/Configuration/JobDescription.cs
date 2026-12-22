using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

namespace Invokable.Configuration;

/// <summary>Describes the target method and options used to create a runtime job.</summary>
/// <param name="Id">The stable identifier of the job; it is assigned at registration and does not change afterwards.</param>
/// <param name="TargetObject">An optional explicit target instance; when null, Invokable.Core creates one.</param>
/// <param name="TargetMethod">The reflected method that will be invoked.</param>
/// <remarks>The description is used during configuration; the runtime job is created later by <see cref="Invokable.Factory.IJobFactory"/>.</remarks>
public sealed record JobDescription(string Id, object? TargetObject, MethodInfo TargetMethod)
{
    /// <summary>Gets the stable identifier used to register the job; it is assigned at registration and does not change afterwards.</summary>
    public string Id { get; } = Id;

    /// <summary>Gets or sets the human-readable name used by logs and status messages.</summary>
    public string Name { get; internal set; } = Id;

    /// <summary>Gets or sets how an automatically created target object is reused.</summary>
    public TargetObjectLifetime TargetObjectLifetime { get; internal set; } = TargetObject is null ? TargetObjectLifetime.Scoped : TargetObjectLifetime.Singleton;

    /// <summary>Gets the feature descriptions attached to this job.</summary>
    public Dictionary<object, object?> Features { get; set; } = new Dictionary<object, object?>();

    /// <summary>Gets the default argument values for target-method parameters that are not supplied per execution.</summary>
    public Dictionary<string, object?> DefaultArguments { get; internal set; } = new Dictionary<string, object?>();

    /// <summary>Gets the maximum number of parallel executions of the job; <see langword="null"/> means unlimited.</summary>
    public int? MaxConcurrency { get; internal set; }

    /// <summary>Gets the maximum number of waiting executions; <see langword="null"/> means no queue, <c>0</c> means unbounded.</summary>
    public int? MaxQueueDepth { get; internal set; }

    /// <summary>Gets the maximum duration of an execution; <see langword="null"/> means unlimited.</summary>
    public TimeSpan? Timeout { get; internal set; }

    /// <summary>Gets or sets whether the job accepts executions; a disabled job skips every execution until it is enabled again.</summary>
    public bool Enabled { get; internal set; } = true;

    /// <summary>Gets the kind of logger the job uses; the default logs only into the journal of the job task.</summary>
    public JobLoggerKind LoggerKind { get; internal set; } = JobLoggerKind.Null;

    /// <summary>Gets the custom logger handed over through <c>UseLogger</c>; only set for <see cref="JobLoggerKind.Custom"/>.</summary>
    public ILogger? Logger { get; internal set; }
}
