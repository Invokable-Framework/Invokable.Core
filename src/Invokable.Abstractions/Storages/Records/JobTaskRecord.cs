using System;
using System.Collections.Generic;

namespace Invokable.Storages.Records;

/// <summary>A persistable snapshot of one job task; the data contract between the core services and a storage implementation.</summary>
/// <param name="JobTaskId">The unique identifier of the job task.</param>
/// <param name="JobId">The stable identifier of the job the task belongs to.</param>
/// <param name="SignalDate">The UTC time at which execution was requested.</param>
/// <param name="StartDate">The UTC time at which execution began, if it started.</param>
/// <param name="EndDate">The UTC time at which execution ended, if it finished.</param>
/// <param name="Status">The current or final execution status.</param>
/// <param name="StatusMessage">The status message of the execution, for example the failure reason.</param>
/// <param name="State">The state of the execution, if the target method set one.</param>
/// <param name="Result">The value returned by the target method, if it returned a value.</param>
/// <param name="Arguments">The effective argument values of the execution, keyed by parameter name.</param>
public sealed record JobTaskRecord(
    Guid JobTaskId,
    string JobId,
    DateTime SignalDate,
    DateTime? StartDate,
    DateTime? EndDate,
    JobTaskStatusEnum Status,
    string StatusMessage,
    string? State,
    object? Result,
    IReadOnlyDictionary<string, object?>? Arguments);
