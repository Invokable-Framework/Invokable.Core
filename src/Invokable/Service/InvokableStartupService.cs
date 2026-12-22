using Invokable.Configuration;
using Invokable.Configuration.Module;
using Invokable.Storages;
using Invokable.Storages.Records;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Service;

/// <summary>Runs the startup pipeline: materializes the jobs, restores the persisted definitions and features — the database wins — and hands every job to the module callbacks.</summary>
/// <remarks>The service is registered last, so the restore runs after the schema migration of the storage module.</remarks>
public sealed class InvokableStartupService : IHostedService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private readonly IServiceProvider serviceProvider;
    private readonly ILogger<InvokableStartupService> logger;

    /// <summary>Creates the startup service.</summary>
    /// <param name="serviceProvider">The application service provider; the jobs are materialized through it.</param>
    /// <param name="logger">The logger receiving diagnostics.</param>
    public InvokableStartupService(IServiceProvider serviceProvider, ILogger<InvokableStartupService>? logger = null)
    {
        this.serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        this.logger = logger ?? NullLogger<InvokableStartupService>.Instance;
    }

    /// <inheritdoc />
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        // Layer 1 — code: the job service factory materializes every configured job.
        var jobService = serviceProvider.GetRequiredService<IJobService>();

        // Layer 2 — database wins: the persisted definitions and features overwrite the code state.
        await RestoreDefinitionsAsync(jobService, cancellationToken);
        await RestoreFeaturesAsync(cancellationToken);

        // Layer 3 — extensions: every module configures each materialized job.
        if (jobService is JobService concrete)
        {
            concrete.MarkStarted();
        }

        InvokeConfigureJob(jobService);
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private async Task RestoreDefinitionsAsync(IJobService jobService, CancellationToken cancellationToken)
    {
        var store = serviceProvider.GetService<IJobDefinitionStore>();
        if (store is null)
        {
            return;
        }

        var records = (await store.ReadAllAsync(cancellationToken)).ToDictionary(record => record.JobId);
        var jobs = jobService.ReadAll().OfType<Job>().ToDictionary(job => job.Id);
        var now = DateTime.UtcNow;

        // Matching jobs: the stored operational state wins, and the job is seen again.
        foreach (var job in jobs.Values)
        {
            if (records.TryGetValue(job.Id, out var record))
            {
                job.Name = record.Name;
                job.Enabled = record.Enabled;
                job.MaxConcurrency = record.MaxConcurrency;
                job.MaxQueueDepth = record.MaxQueueDepth;
            }

            await store.UpsertAsync(new JobDefinitionRecord(job.Id, job.Name, job.Enabled, null, job.MaxConcurrency, job.MaxQueueDepth), cancellationToken);
        }

        // Orphaned records: the code no longer defines the job — stamp the moment of discovery, never delete.
        foreach (var record in records.Values)
        {
            if (!jobs.ContainsKey(record.JobId))
            {
                await store.UpsertAsync(record with { LastSeenAt = record.LastSeenAt ?? now }, cancellationToken);
            }
        }

        logger.LogInformation("The job definitions of {Count} persisted jobs were restored.", records.Count);
    }

    private async Task RestoreFeaturesAsync(CancellationToken cancellationToken)
    {
        var store = serviceProvider.GetService<IJobFeatureStore>();
        if (store is null)
        {
            return;
        }

        // Job-scoped features: the persisted value wins, missing keys bootstrap from the code.
        foreach (var collection in serviceProvider.GetServices<JobDescriptionCollection>())
        {
            foreach (var description in collection.ReadAll())
            {
                var stored = await store.ReadForJobAsync(description.Id, cancellationToken);
                foreach (var pair in description.Features)
                {
                    if (pair.Key is not Type featureType || pair.Value is null)
                    {
                        continue;
                    }

                    var featureKey = featureType.FullName!;
                    if (stored.TryGetValue(featureKey, out var configJson))
                    {
                        if (TryDeserialize(configJson, featureType, out var restored))
                        {
                            description.Features[featureType] = restored;
                        }
                    }
                    else
                    {
                        await store.UpsertForJobAsync(description.Id, featureKey, JsonSerializer.Serialize(pair.Value, JsonOptions), cancellationToken);
                    }
                }
            }
        }

        // Global features: the same rule against the captured features of the configuration builder.
        var globalFeatures = serviceProvider.GetService<IReadOnlyDictionary<object, object?>>();
        if (globalFeatures is not null)
        {
            var storedGlobals = await store.ReadGlobalsAsync(cancellationToken);
            foreach (var pair in globalFeatures)
            {
                if (pair.Key is not Type featureType || pair.Value is null)
                {
                    continue;
                }

                var featureKey = featureType.FullName!;
                if (storedGlobals.TryGetValue(featureKey, out var configJson))
                {
                    if (TryDeserialize(configJson, featureType, out var restored) && globalFeatures is IDictionary<object, object?> mutable)
                    {
                        // The registered instance is the live dictionary of the configuration builder.
                        mutable[featureType] = restored;
                    }
                }
                else
                {
                    await store.UpsertGlobalAsync(featureKey, JsonSerializer.Serialize(pair.Value, JsonOptions), cancellationToken);
                }
            }
        }
    }

    private bool TryDeserialize(string configJson, Type featureType, out object? restored)
    {
        try
        {
            restored = JsonSerializer.Deserialize(configJson, featureType, JsonOptions);
            return true;
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Deserializing the persisted feature '{FeatureType}' failed; the code value remains.", featureType.FullName);
            restored = null;
            return false;
        }
    }

    private void InvokeConfigureJob(IJobService jobService)
    {
        var modules = serviceProvider.GetService<IInvokableModuleManager>()?.Modules;
        if (modules is null || modules.Count == 0)
        {
            return;
        }

        foreach (var job in jobService.ReadAll())
        {
            foreach (var module in modules)
            {
                try
                {
                    module.ConfigureJob(serviceProvider, job);
                }
                catch (Exception exception)
                {
                    logger.LogWarning(exception, "The module {Module} failed to configure the job {JobId}.", module.Name, job.Id);
                }
            }
        }
    }
}
