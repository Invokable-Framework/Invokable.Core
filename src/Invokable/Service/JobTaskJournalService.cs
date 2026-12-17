using Invokable.Observability;
using Invokable.Storages;
using Invokable.Storages.Records;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace Invokable.Service;

/// <summary>Coordinates the journal of job tasks; the service is the single owner of every journal buffer, publishes a journal event for every recorded entry, and hands records to the registered store.</summary>
/// <remarks>Without a registered <see cref="IJobTaskJournalStore"/> the journal works cache-only and entries live in memory only. With one, records are written in the background in recording order — an execution never waits on the store.</remarks>
public sealed class JobTaskJournalService : IJobTaskJournalService, IDisposable
{
    private readonly IInvokableEventPublisher? eventPublisher;
    private readonly IJobTaskJournalStore? store;
    private readonly ILogger<JobTaskJournalService> logger;
    private readonly ConcurrentDictionary<Guid, JournalBuffer> buffers = new ConcurrentDictionary<Guid, JournalBuffer>();
    private readonly Channel<JobTaskJournalRecord> pendingRecords;
    private readonly Task writerTask;

    /// <summary>Creates the journal service.</summary>
    /// <param name="logger">The logger receiving diagnostics.</param>
    /// <param name="eventPublisher">Optional publisher for journal events.</param>
    /// <param name="store">Optional store receiving every record; without one the journal works cache-only.</param>
    public JobTaskJournalService(ILogger<JobTaskJournalService>? logger = null, IInvokableEventPublisher? eventPublisher = null, IJobTaskJournalStore? store = null)
    {
        this.logger = logger ?? NullLogger<JobTaskJournalService>.Instance;
        this.eventPublisher = eventPublisher;
        this.store = store;

        pendingRecords = Channel.CreateUnbounded<JobTaskJournalRecord>(new UnboundedChannelOptions { SingleReader = true });
        writerTask = Task.Run(WritePendingRecordsAsync);
    }

    /// <inheritdoc />
    public void Record(IJobTask jobTask, JobTaskJournalEntry entry)
    {
        ArgumentNullException.ThrowIfNull(jobTask);
        ArgumentNullException.ThrowIfNull(entry);

        buffers.GetOrAdd(jobTask.JobTaskId, _ => new JournalBuffer()).Add(entry);

        if (store is not null)
        {
            pendingRecords.Writer.TryWrite(new JobTaskJournalRecord(jobTask.Job.Id, jobTask.JobTaskId, entry.Timestamp, entry.Level, entry.Message, entry.StackTrace));
        }

        if (eventPublisher is not null)
        {
            _ = PublishJournalEventAsync(jobTask, entry);
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<JobTaskJournalEntry>> ReadEntriesAsync(Guid jobTaskId)
    {
        if (buffers.TryGetValue(jobTaskId, out var buffer))
        {
            return buffer.Snapshot();
        }

        if (store is not null)
        {
            var records = await store.ReadAsync(jobTaskId);
            return records
                .Select(record => new JobTaskJournalEntry(record.Timestamp, record.Level, record.Message, record.StackTrace))
                .ToArray();
        }

        return Array.Empty<JobTaskJournalEntry>();
    }

    /// <inheritdoc />
    public void Discard(Guid jobTaskId)
    {
        buffers.TryRemove(jobTaskId, out _);
    }

    private async Task WritePendingRecordsAsync()
    {
        await foreach (var record in pendingRecords.Reader.ReadAllAsync())
        {
            try
            {
                await store!.AppendAsync(record);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Appending the journal record of job task {JobTaskId} to the store failed.", record.JobTaskId);
            }
        }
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

    /// <summary>Stops the background writer after flushing the buffered records to the store.</summary>
    public void Dispose()
    {
        pendingRecords.Writer.TryComplete();

        try
        {
            writerTask.GetAwaiter().GetResult();
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Flushing the journal records on shutdown failed.");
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
