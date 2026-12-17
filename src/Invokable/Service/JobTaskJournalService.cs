using Invokable.Observability;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Service;

/// <summary>Coordinates the journal of job tasks; the service is the single owner of every journal buffer and publishes a journal event for every recorded entry.</summary>
/// <remarks>The journal lives in memory as a cache; durable storage is not part of Invokable.Core and can be added later without changing the journal consumers.</remarks>
public sealed class JobTaskJournalService : IJobTaskJournalService
{
    private readonly IInvokableEventPublisher? eventPublisher;
    private readonly ILogger<JobTaskJournalService> logger;
    private readonly ConcurrentDictionary<Guid, JournalBuffer> buffers = new ConcurrentDictionary<Guid, JournalBuffer>();

    /// <summary>Creates the journal service.</summary>
    /// <param name="logger">The logger receiving diagnostics.</param>
    /// <param name="eventPublisher">Optional publisher for journal events.</param>
    public JobTaskJournalService(ILogger<JobTaskJournalService>? logger = null, IInvokableEventPublisher? eventPublisher = null)
    {
        this.logger = logger ?? NullLogger<JobTaskJournalService>.Instance;
        this.eventPublisher = eventPublisher;
    }

    /// <inheritdoc />
    public void Record(IJobTask jobTask, JobTaskJournalEntry entry)
    {
        ArgumentNullException.ThrowIfNull(jobTask);
        ArgumentNullException.ThrowIfNull(entry);

        buffers.GetOrAdd(jobTask.JobTaskId, _ => new JournalBuffer()).Add(entry);

        if (eventPublisher is not null)
        {
            _ = PublishJournalEventAsync(jobTask, entry);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<JobTaskJournalEntry> ReadEntries(Guid jobTaskId)
    {
        return buffers.TryGetValue(jobTaskId, out var buffer) ? buffer.Snapshot() : Array.Empty<JobTaskJournalEntry>();
    }

    /// <inheritdoc />
    public void Discard(Guid jobTaskId)
    {
        buffers.TryRemove(jobTaskId, out _);
    }

    private async Task PublishJournalEventAsync(IJobTask jobTask, JobTaskJournalEntry entry)
    {
        try
        {
            await eventPublisher!.PublishAsync(new JobTaskJournalEvent(jobTask, entry), CancellationToken.None);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Publishing the journal event of job task {JobTaskId} failed.", jobTask.JobTaskId);
        }
    }

    /// <summary>The in-memory cache of one job task journal; each buffer is guarded by its own lock, so parallel executions do not contend.</summary>
    private sealed class JournalBuffer
    {
        private readonly object syncRoot = new object();
        private readonly List<JobTaskJournalEntry> entries = new List<JobTaskJournalEntry>();

        /// <summary>Appends an entry to the buffer.</summary>
        /// <param name="entry">The entry to append.</param>
        public void Add(JobTaskJournalEntry entry)
        {
            lock (syncRoot)
            {
                entries.Add(entry);
            }
        }

        /// <summary>Returns a snapshot of the buffered entries in recording order.</summary>
        /// <returns>The entries in recording order.</returns>
        public JobTaskJournalEntry[] Snapshot()
        {
            lock (syncRoot)
            {
                return entries.ToArray();
            }
        }
    }
}
