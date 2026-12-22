using Invokable.Configuration;
using Invokable.Configuration.Module;
using Microsoft.Extensions.DependencyInjection;

namespace Invokable.Test.Configuration;

/// <summary>The module the discovery tests expect to stay ignored: it carries no opt-in attribute.</summary>
public sealed class UndiscoverableTestModule : IInvokableModule
{
    /// <inheritdoc />
    public string Name => "Invokable.Test.Undiscoverable";

    /// <inheritdoc />
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<UndiscoverableModuleMarker>();
    }

    /// <inheritdoc />
    public void Configure(IInvokableConfigurationBuilder builder)
    {
    }
}

/// <summary>Proves through its absence that the module without the attribute was not applied.</summary>
public sealed class UndiscoverableModuleMarker
{
}
