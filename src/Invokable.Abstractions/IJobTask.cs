using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable;

/// <summary>Represents one execution of an <see cref="IJob"/>.</summary>
public interface IJobTask
{
    /// <summary>Gets the unique identifier used to correlate this execution.</summary>
    Guid JobTaskId { get; }

    /// <summary>Gets the job definition that is being executed.</summary>
    IJob Job { get; }

    /// <summary>Gets the UTC time at which execution was requested.</summary>
    DateTime SignalDate { get; }

    /// <summary>Gets the UTC time at which execution began, or <see langword="null"/> if it did not start.</summary>
    DateTime? StartDate { get; }

    /// <summary>Gets the UTC time at which execution ended.</summary>
    DateTime? EndDate { get; }

    /// <summary>Gets the time spent after execution started, when both timestamps are available.</summary>
    TimeSpan? ExecutionDuration { get; }

    /// <summary>Gets the total time from the execution signal until completion.</summary>
    TimeSpan? TotalDuration { get; }

    /// <summary>Gets the current or final execution status.</summary>
    JobTaskStatus Status { get; }

    /// <summary>Gets the value returned by the target method, if it returned a value.</summary>
    object? Result { get; }

    /// <summary>Gets the task that completes when the execution lifecycle of this job task has finished.</summary>
    Task Task { get; }

    /// <summary>Gets the cancellation token that is linked with this job task execution.</summary>
    CancellationToken CancellationToken { get; }

    /// <summary>Gets the effective argument values of this execution; defaults from the job are merged with the explicit arguments of the signal.</summary>
    IReadOnlyDictionary<string, object?> Arguments { get; }

    /// <summary>Gets the state of the running execution; the target method sets it through the execution context (for example for dashboards).</summary>
    string? State { get; }

    /// <summary>Gets the journal of this job task; every log entry of the execution is recorded here.</summary>
    IReadOnlyList<JobTaskJournalEntry> Journal { get; }
}
