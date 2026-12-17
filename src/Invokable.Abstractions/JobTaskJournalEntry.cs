using Microsoft.Extensions.Logging;
using System;

namespace Invokable
{
    /// <summary>A single journal entry recorded during a job task execution.</summary>
    /// <param name="Timestamp">The UTC time at which the entry was recorded.</param>
    /// <param name="Level">The log level of the entry.</param>
    /// <param name="Message">The formatted message of the entry.</param>
    /// <param name="StackTrace">The full representation of the logged exception, or <see langword="null"/> when the entry carries no exception.</param>
    public sealed record JobTaskJournalEntry(DateTime Timestamp, LogLevel Level, string Message, string? StackTrace = null);
}
