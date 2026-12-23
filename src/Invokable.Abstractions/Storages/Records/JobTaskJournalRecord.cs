using System;
using Microsoft.Extensions.Logging;

namespace Invokable.Storages.Records;

/// <summary>A persistable journal entry; the data contract between the core services and a storage implementation.</summary>
/// <param name="JobId">The stable identifier of the job the entry belongs to.</param>
/// <param name="JobTaskId">The unique identifier of the job task the entry belongs to.</param>
/// <param name="Timestamp">The UTC time at which the entry was recorded.</param>
/// <param name="Level">The log level of the entry.</param>
/// <param name="Message">The formatted message of the entry.</param>
/// <param name="StackTrace">The full representation of the logged exception, or <see langword="null"/> when the entry carries no exception.</param>
public sealed record JobTaskJournalRecord(string JobId, Guid JobTaskId, DateTime Timestamp, LogLevel Level, string Message, string? StackTrace);
