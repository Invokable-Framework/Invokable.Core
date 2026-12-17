using Invokable.Configuration;
using Invokable.Storages;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Service;

/// <summary>Reads the global features: from the registered store when present, otherwise from the attachments of the configuration builder.</summary>
public sealed class GlobalFeatureService : IGlobalFeatureService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private readonly IReadOnlyDictionary<object, object?> globalFeatures;
    private readonly IJobFeatureStore? store;
    private readonly ILogger<GlobalFeatureService> logger;

    /// <summary>Creates the global feature service.</summary>
    /// <param name="globalFeatures">The live feature dictionary of the configuration builder.</param>
    /// <param name="store">Optional store serving the persisted features.</param>
    /// <param name="logger">The logger receiving diagnostics.</param>
    public GlobalFeatureService(IReadOnlyDictionary<object, object?> globalFeatures, IJobFeatureStore? store = null, ILogger<GlobalFeatureService>? logger = null)
    {
        this.globalFeatures = globalFeatures ?? throw new ArgumentNullException(nameof(globalFeatures));
        this.store = store;
        this.logger = logger ?? NullLogger<GlobalFeatureService>.Instance;
    }

    /// <inheritdoc />
    public async Task<TFeature?> GetFeatureAsync<TFeature>(CancellationToken cancellationToken = default) where TFeature : class
    {
        if (store is not null)
        {
            var globals = await store.ReadGlobalsAsync(cancellationToken);
            if (globals.TryGetValue(typeof(TFeature).FullName!, out var configJson))
            {
                return JsonSerializer.Deserialize<TFeature>(configJson, JsonOptions);
            }

            return null;
        }

        return globalFeatures.TryGetValue(typeof(TFeature), out var value) && value is TFeature typed ? typed : null;
    }

    /// <inheritdoc />
    public TFeature? GetFeature<TFeature>() where TFeature : class
    {
        return GetFeatureAsync<TFeature>().GetAwaiter().GetResult();
    }
}
