using System;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Service;

/// <summary>Reads the job-scoped features persisted for a job; implemented by a storage package and used optionally by the core services.</summary>
/// <remarks>Without a registered store, job features are served from the in-memory job descriptions of the application.</remarks>
public interface IJobFeatureService
{
    /// <summary>Reads the feature of a job identified by the feature type, or <see langword="default"/> when none is persisted or attached.</summary>
    /// <typeparam name="TFeature">The type identifying the feature; it must be JSON-deserializable.</typeparam>
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <param name="cancellationToken">The token that cancels the read.</param>
    /// <returns>The feature of the job, or <see langword="default"/> when none exists.</returns>
    Task<TFeature?> GetFeatureAsync<TFeature>(string jobId, CancellationToken cancellationToken = default) where TFeature : class;

    /// <summary>Reads the feature of a job identified by the feature type synchronously; blocks the calling thread until the feature is read.</summary>
    /// <remarks>The synchronous variant for synchronous target methods that cannot use <see cref="GetFeatureAsync{TFeature}(string, CancellationToken)"/>.</remarks>
    /// <typeparam name="TFeature">The type identifying the feature; it must be JSON-deserializable.</typeparam>
    /// <param name="jobId">The stable identifier of the job.</param>
    /// <returns>The feature of the job, or <see langword="default"/> when none exists.</returns>
    TFeature? GetFeature<TFeature>(string jobId) where TFeature : class;
}
