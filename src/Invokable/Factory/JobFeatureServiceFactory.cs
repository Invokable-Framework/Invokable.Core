using Invokable.Configuration;
using Invokable.Service;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;

namespace Invokable.Factory;

/// <summary>Creates the job feature service over the registered job descriptions.</summary>
public sealed class JobFeatureServiceFactory
{
    /// <summary>Creates the job feature service.</summary>
    /// <param name="descriptions">The job descriptions serving the attached job features.</param>
    /// <param name="logger">The logger receiving diagnostics.</param>
    /// <returns>The job feature service reading the job features from the supplied descriptions.</returns>
    public JobFeatureService CreateService(IReadOnlyList<JobDescription> descriptions, ILogger<JobFeatureService>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(descriptions);

        return new JobFeatureService(descriptions, logger);
    }
}
