using Invokable.Configuration;
using Invokable.Configuration.Module;
using Microsoft.Extensions.DependencyInjection;
using System;

namespace Invokable.Test.Configuration;

/// <summary>The module the discovery tests expect to be found: it carries the opt-in attribute and registers a marker service.</summary>
[InvokableModuleAutoDiscoverOptIn]
public sealed class DiscoverableTestModule : IInvokableModule
{
    /// <inheritdoc />
    public string Name => "Invokable.Test.Discoverable";

    /// <inheritdoc />
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<DiscoverableModuleMarker>();
    }

    /// <inheritdoc />
    public void Configure(IInvokableConfigurationBuilder builder)
    {
    }
}

/// <summary>Proves through its single registration that the module was applied at most once.</summary>
public sealed class DiscoverableModuleMarker
{
}
