using Invokable.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Invokable.Module;

public interface IInvokableModule
{
    string Name { get; }

    void ConfigureServices(IServiceCollection services);

    void Configure(IInvokableConfigurationBuilder builder);
}