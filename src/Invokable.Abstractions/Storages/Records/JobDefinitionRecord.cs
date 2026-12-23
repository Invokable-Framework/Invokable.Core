using System;

namespace Invokable.Storages.Records;

/// <summary>Persisted operational definition state of a job.</summary>
/// <param name="JobId">The stable identifier of the job.</param>
/// <param name="Name">The display name of the job.</param>
/// <param name="Enabled">Whether the job accepts executions.</param>
/// <param name="LastSeenAt">The moment the restore no longer found the job; <see langword="null"/> while the job is seen.</param>
/// <param name="MaxConcurrency">The maximum number of parallel executions, or <see langword="null"/> for unlimited.</param>
/// <param name="MaxQueueDepth">The maximum number of waiting executions, <c>0</c> for an unbounded queue, or <see langword="null"/> for no queue.</param>
public sealed record JobDefinitionRecord(string JobId, string Name, bool Enabled, DateTime? LastSeenAt = null, int? MaxConcurrency = null, int? MaxQueueDepth = null);
