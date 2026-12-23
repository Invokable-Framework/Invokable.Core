using System;
using System.Collections.Generic;
using System.Threading;
using Invokable.Storages.Records;
using System.Threading.Tasks;

namespace Invokable.Storages;

/// <summary>Persists job tasks durably; implemented by a storage package and used optionally by the core services.</summary>
/// <remarks>
/// Without a registration the core services work cache-only and job tasks live in memory only.
/// Implementations must not block an execution: long-running writes are buffered internally.
/// Cache eviction never removes persisted rows — the store is the archive.
/// </remarks>
public interface IJobTaskStore
{
    /// <summary>Inserts the job task or updates its current state.</summary>
    /// <param name="record">The snapshot of the job task to persist.</param>
    /// <param name="cancellationToken">The token that cancels the write.</param>
    /// <returns>A task that completes when the record is persisted.</returns>
    Task UpsertAsync(JobTaskRecord record, CancellationToken cancellationToken = default);

    /// <summary>Reads the persisted job tasks of one job in recording order.</summary>
    /// <param name="jobId">The stable identifier of the job whose tasks are read.</param>
    /// <param name="cancellationToken">The token that cancels the read.</param>
    /// <returns>The persisted job tasks of the job in recording order.</returns>
    Task<IReadOnlyList<JobTaskRecord>> ReadByJobAsync(string jobId, CancellationToken cancellationToken = default);
}
