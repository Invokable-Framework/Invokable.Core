using Invokable.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Invokable.Module;

/// <summary>Contributes services and Invokable registrations to an application.</summary>
public interface IInvokableModule
{
    /// <summary>Gets the unique, human-readable module name.</summary>
    string Name { get; }

    /// <summary>Registers services used by the module.</summary>
    /// <param name="services">The service collection receiving module services.</param>
    void ConfigureServices(IServiceCollection services);

    /// <summary>Registers jobs and extension components supplied by the module.</summary>
    /// <param name="builder">The Invokable builder receiving module registrations.</param>
    void Configure(IInvokableConfigurationBuilder builder);
}