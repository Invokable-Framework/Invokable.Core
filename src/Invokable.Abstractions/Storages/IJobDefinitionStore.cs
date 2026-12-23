using Invokable.Storages.Records;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Storages;

/// <summary>Persists the operational definition state of jobs; implemented by a storage package and used optionally by the core services.</summary>
/// <remarks>The write-through keeps the stored state current on rename and enable/disable; the startup restore reads and maintains the state through <see cref="ReadAllAsync"/>, and the <c>IJobService</c> owns the orphaned-definition transparency and cleanup over it.</remarks>
public interface IJobDefinitionStore
{
    /// <summary>Inserts or updates the persisted definition state of a job.</summary>
    /// <param name="record">The definition state to persist.</param>
    /// <param name="cancellationToken">The token that cancels the upsert.</param>
    /// <returns>A task that completes when the state is persisted.</returns>
    Task UpsertAsync(JobDefinitionRecord record, CancellationToken cancellationToken = default);

    /// <summary>Reads all persisted definition states.</summary>
    /// <param name="cancellationToken">The token that cancels the read.</param>
    /// <returns>All persisted definition states.</returns>
    Task<IReadOnlyList<JobDefinitionRecord>> ReadAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Removes the persisted definition state of a job.</summary>
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <param name="cancellationToken">The token that cancels the removal.</param>
    /// <returns>A task that completes when the state is removed.</returns>
    Task RemoveAsync(string jobId, CancellationToken cancellationToken = default);
}
