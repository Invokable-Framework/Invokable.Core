using Microsoft.Extensions.Logging;
using System;

namespace Invokable.Service
{
    /// <summary>Logger of a job task execution; every entry is recorded through the journal service and forwarded to the configured target logger.</summary>
    internal sealed class JobTaskLogger : ILogger, IDisposable
    {
        private readonly JobTask jobTask;
        private readonly IJobTaskJournalService journalService;
        private readonly ILogger target;
        private readonly IDisposable? scope;

        /// <summary>Creates the job task logger.</summary>
        /// <param name="jobTask">The job task whose journal receives every entry.</param>
        /// <param name="journalService">The journal service owning the journal of the job task.</param>
        /// <param name="target">The logger the entries are forwarded to.</param>
        public JobTaskLogger(JobTask jobTask, IJobTaskJournalService journalService, ILogger target)
        {
            this.jobTask = jobTask ?? throw new ArgumentNullException(nameof(jobTask));
            this.journalService = journalService ?? throw new ArgumentNullException(nameof(journalService));
            this.target = target ?? throw new ArgumentNullException(nameof(target));

            // The forwarded entries carry the same correlation scope as the service logger.
            scope = target.BeginScope(new Dictionary<string, object>
            {
                ["JobTaskId"] = jobTask.JobTaskId,
                ["JobName"] = jobTask.Job?.Name ?? string.Empty
            });
        }

        /// <inheritdoc />
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
        {
            return target.BeginScope(state);
        }

        /// <inheritdoc />
        /// <remarks>The journal records every level; forwarding is decided by the target logger.</remarks>
        public bool IsEnabled(LogLevel logLevel) => true;

        /// <inheritdoc />
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            ArgumentNullException.ThrowIfNull(formatter);

            journalService.Record(jobTask, new JobTaskJournalEntry(DateTime.UtcNow, logLevel, formatter(state, exception), exception?.ToString()));

            if (target.IsEnabled(logLevel))
            {
                target.Log(logLevel, eventId, state, exception, formatter);
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            scope?.Dispose();
        }
    }
}
