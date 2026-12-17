using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Service;

/// <summary>Reads the global features attached to the configuration builder; the store serves as the durable archive only.</summary>
public sealed class GlobalFeatureService : IGlobalFeatureService
{
    private readonly IReadOnlyDictionary<object, object?> globalFeatures;
    private readonly ILogger<GlobalFeatureService> logger;

    /// <summary>Creates the global feature service.</summary>
    /// <param name="globalFeatures">The live feature dictionary of the configuration builder.</param>
    /// <param name="logger">The logger receiving diagnostics.</param>
    public GlobalFeatureService(IReadOnlyDictionary<object, object?> globalFeatures, ILogger<GlobalFeatureService>? logger = null)
    {
        this.globalFeatures = globalFeatures ?? throw new ArgumentNullException(nameof(globalFeatures));
        this.logger = logger ?? NullLogger<GlobalFeatureService>.Instance;
    }

    /// <inheritdoc />
    public Task<TFeature?> GetFeatureAsync<TFeature>(CancellationToken cancellationToken = default) where TFeature : class
    {
        return Task.FromResult(GetFeature<TFeature>());
    }

    /// <inheritdoc />
    public TFeature? GetFeature<TFeature>() where TFeature : class
    {
        return globalFeatures.TryGetValue(typeof(TFeature), out var value) && value is TFeature typed ? typed : null;
    }
}
