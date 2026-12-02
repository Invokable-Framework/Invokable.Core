using Invokable.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Text;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInvokable(this IServiceCollection services, Action<IInvokableConfigurationBuilder>? configure = null)
    {
        //TODO: Register Invokable services here

        var builder = new InvokableConfigurationBuilder(services);
        configure?.Invoke(builder);

        return services;
    }
}

