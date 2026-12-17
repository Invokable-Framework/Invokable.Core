using System;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Service;

/// <summary>Reads the global features attached to the configuration or persisted in a store.</summary>
/// <remarks>Without a registered store, global features are served from the attachments of the configuration builder.</remarks>
public interface IGlobalFeatureService
{
    /// <summary>Reads the global feature identified by the feature type, or <see langword="default"/> when none is persisted or attached.</summary>
    /// <typeparam name="TFeature">The type identifying the feature; it must be JSON-deserializable.</typeparam>
    /// <param name="cancellationToken">The token that cancels the read.</param>
    /// <returns>The global feature, or <see langword="default"/> when none exists.</returns>
    Task<TFeature?> GetFeatureAsync<TFeature>(CancellationToken cancellationToken = default) where TFeature : class;

    /// <summary>Reads the global feature identified by the feature type synchronously; blocks the calling thread until the feature is read.</summary>
    /// <remarks>The synchronous variant for synchronous target methods that cannot use <see cref="GetFeatureAsync{TFeature}(CancellationToken)"/>.</remarks>
    /// <typeparam name="TFeature">The type identifying the feature; it must be JSON-deserializable.</typeparam>
    /// <returns>The global feature, or <see langword="default"/> when none exists.</returns>
    TFeature? GetFeature<TFeature>() where TFeature : class;
}
