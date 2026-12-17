using System;
using System.Collections.Generic;
using System.Threading;
using Invokable.Storages.Records;
using System.Threading.Tasks;

namespace Invokable.Storages;

/// <summary>Persists journal entries durably; implemented by a storage package and used optionally by the core services.</summary>
/// <remarks>
/// Without a registration the journal works cache-only and entries live in memory only.
/// Implementations must not block an execution: long-running writes are buffered internally.
/// Cache eviction never removes persisted entries — the store is the archive.
/// </remarks>
public interface IJobTaskJournalStore
{
    /// <summary>Appends a journal record to the store.</summary>
    /// <param name="record">The record to append.</param>
    /// <param name="cancellationToken">The token that cancels the append.</param>
    /// <returns>A task that completes when the record is persisted.</returns>
    Task AppendAsync(JobTaskJournalRecord record, CancellationToken cancellationToken = default);

    /// <summary>Reads the persisted journal records of one job task in recording order.</summary>
    /// <param name="jobTaskId">The unique identifier of the job task whose records are read.</param>
    /// <param name="cancellationToken">The token that cancels the read.</param>
    /// <returns>The records in recording order.</returns>
    Task<IReadOnlyList<JobTaskJournalRecord>> ReadAsync(Guid jobTaskId, CancellationToken cancellationToken = default);
}
