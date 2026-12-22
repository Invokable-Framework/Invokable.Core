using System;

namespace Invokable.Service;

/// <summary>The runtime view of a persisted job definition — one of the orphaned definitions the job service no longer knows.</summary>
/// <param name="JobId">The stable identifier of the job.</param>
/// <param name="Name">The display name of the definition.</param>
/// <param name="Enabled">Whether the definition is enabled.</param>
/// <param name="LastSeenAt">The moment the startup restore no longer found the job, or <see langword="null"/> when the restore has not flagged it.</param>
/// <param name="MaxConcurrency">The maximum number of parallel executions, or <see langword="null"/> for unlimited.</param>
/// <param name="MaxQueueDepth">The maximum number of waiting executions, or <see langword="null"/> for no queue.</param>
public sealed record JobDefinitionInfo(string JobId, string Name, bool Enabled, DateTime? LastSeenAt, int? MaxConcurrency, int? MaxQueueDepth);
