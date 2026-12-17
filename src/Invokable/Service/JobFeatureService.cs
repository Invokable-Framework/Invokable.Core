using Invokable.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Service;

/// <summary>Reads the job-scoped features of a job from the in-memory job descriptions; the store serves as the durable archive only.</summary>
public sealed class JobFeatureService : IJobFeatureService
{
    private readonly IReadOnlyList<JobDescription> descriptions;
    private readonly ILogger<JobFeatureService> logger;

    /// <summary>Creates the job feature service.</summary>
    /// <param name="descriptions">The job descriptions serving the attached features.</param>
    /// <param name="logger">The logger receiving diagnostics.</param>
    public JobFeatureService(IReadOnlyList<JobDescription>? descriptions = null, ILogger<JobFeatureService>? logger = null)
    {
        this.descriptions = descriptions ?? Array.Empty<JobDescription>();
        this.logger = logger ?? NullLogger<JobFeatureService>.Instance;
    }

    /// <inheritdoc />
    public Task<TFeature?> GetFeatureAsync<TFeature>(string jobId, CancellationToken cancellationToken = default) where TFeature : class
    {
        return Task.FromResult(GetFeature<TFeature>(jobId));
    }

    /// <inheritdoc />
    public TFeature? GetFeature<TFeature>(string jobId) where TFeature : class
    {
        ArgumentNullException.ThrowIfNull(jobId);

        foreach (var description in descriptions)
        {
            if (description.Id == jobId)
            {
                description.GetFeature<TFeature>(out var attached);
                return attached;
            }
        }

        return null;
    }
}
