using Invokable.Configuration;
using Invokable.Storages;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Service;

/// <summary>Reads the job-scoped features of a job: from the registered store when present, otherwise from the in-memory job descriptions.</summary>
public sealed class JobFeatureService : IJobFeatureService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private readonly IJobFeatureStore? store;
    private readonly JobDescriptionCollection? descriptions;
    private readonly ILogger<JobFeatureService> logger;

    /// <summary>Creates the job feature service.</summary>
    /// <param name="store">Optional store serving the persisted features.</param>
    /// <param name="descriptions">Optional collection of the job descriptions serving attached features without a store.</param>
    /// <param name="logger">The logger receiving diagnostics.</param>
    public JobFeatureService(IJobFeatureStore? store = null, JobDescriptionCollection? descriptions = null, ILogger<JobFeatureService>? logger = null)
    {
        this.store = store;
        this.descriptions = descriptions;
        this.logger = logger ?? NullLogger<JobFeatureService>.Instance;
    }

    /// <inheritdoc />
    public async Task<TFeature?> GetFeatureAsync<TFeature>(string jobId, CancellationToken cancellationToken = default) where TFeature : class
    {
        ArgumentNullException.ThrowIfNull(jobId);

        if (store is not null)
        {
            var features = await store.ReadForJobAsync(jobId, cancellationToken);
            if (features.TryGetValue(typeof(TFeature).FullName!, out var configJson))
            {
                return JsonSerializer.Deserialize<TFeature>(configJson, JsonOptions);
            }

            return null;
        }

        if (descriptions?.Find(jobId) is { } description)
        {
            description.GetFeature<TFeature>(out var attached);
            return attached;
        }

        return null;
    }

    /// <inheritdoc />
    public TFeature? GetFeature<TFeature>(string jobId) where TFeature : class
    {
        ArgumentNullException.ThrowIfNull(jobId);

        return GetFeatureAsync<TFeature>(jobId).GetAwaiter().GetResult();
    }
}
