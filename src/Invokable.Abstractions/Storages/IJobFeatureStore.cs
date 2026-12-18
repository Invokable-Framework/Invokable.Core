using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Storages;

/// <summary>Persists job-scoped and global features durably; implemented by a storage package and used optionally by the core services.</summary>
/// <remarks>
/// Without a registration, features are not persisted — job features are then served from the in-memory job descriptions and global features from the configuration attachments.
/// A <see langword="null"/> job identifier marks a global entry; a job identifier marks a job-scoped entry.
/// </remarks>
public interface IJobFeatureStore
{
    /// <summary>Replaces all persisted features of one job with the supplied set; entries of other jobs are untouched.</summary>
    /// <param name="jobId">The stable identifier of the job whose features are replaced.</param>
    /// <param name="features">The features of the job, keyed by feature key with their JSON configuration.</param>
    /// <param name="cancellationToken">The token that cancels the replacement.</param>
    /// <returns>A task that completes when the features are persisted.</returns>
    Task ReplaceForJobAsync(string jobId, IReadOnlyDictionary<string, string> features, CancellationToken cancellationToken = default);

    /// <summary>Inserts a global feature or updates its current state.</summary>
    /// <param name="featureKey">The key identifying the feature.</param>
    /// <param name="configJson">The JSON configuration of the feature.</param>
    /// <param name="cancellationToken">The token that cancels the write.</param>
    /// <returns>A task that completes when the feature is persisted.</returns>
    Task UpsertGlobalAsync(string featureKey, string configJson, CancellationToken cancellationToken = default);

    /// <summary>Inserts or updates one job-scoped feature row without touching the other keys of the job.</summary>
    /// <param name="jobId">The stable identifier of the job whose feature is written.</param>
    /// <param name="featureKey">The key identifying the feature.</param>
    /// <param name="configJson">The JSON configuration of the feature.</param>
    /// <param name="cancellationToken">The token that cancels the write.</param>
    /// <returns>A task that completes when the feature is persisted.</returns>
    Task UpsertForJobAsync(string jobId, string featureKey, string configJson, CancellationToken cancellationToken = default);

    /// <summary>Reads all persisted features of one job, keyed by feature key.</summary>
    /// <param name="jobId">The stable identifier of the job whose features are read.</param>
    /// <param name="cancellationToken">The token that cancels the read.</param>
    /// <returns>The features of the job keyed by feature key.</returns>
    Task<IReadOnlyDictionary<string, string>> ReadForJobAsync(string jobId, CancellationToken cancellationToken = default);

    /// <summary>Reads all persisted global features, keyed by feature key.</summary>
    /// <param name="cancellationToken">The token that cancels the read.</param>
    /// <returns>The global features keyed by feature key.</returns>
    Task<IReadOnlyDictionary<string, string>> ReadGlobalsAsync(CancellationToken cancellationToken = default);
}
