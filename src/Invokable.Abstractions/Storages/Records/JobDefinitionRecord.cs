using System;

namespace Invokable.Storages.Records;

/// <summary>Persisted operational definition state of a job.</summary>
/// <param name="JobId">The stable identifier of the job.</param>
/// <param name="Name">The display name of the job.</param>
/// <param name="Enabled">Whether the job accepts executions.</param>
public sealed record JobDefinitionRecord(string JobId, string Name, bool Enabled);
