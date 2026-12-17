using Invokable.Service;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;

namespace Invokable.Factory;

/// <summary>Creates the global feature service over the features attached to the configuration builder.</summary>
public sealed class GlobalFeatureServiceFactory
{
    /// <summary>Creates the global feature service.</summary>
    /// <param name="globalFeatures">The live feature dictionary of the configuration builder.</param>
    /// <param name="logger">The logger receiving diagnostics.</param>
    /// <returns>The global feature service reading the global features from the supplied dictionary.</returns>
    public GlobalFeatureService CreateService(IReadOnlyDictionary<object, object?> globalFeatures, ILogger<GlobalFeatureService>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(globalFeatures);

        return new GlobalFeatureService(globalFeatures, logger);
    }
}
