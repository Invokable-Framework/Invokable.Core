using Invokable.Conditions;
using Invokable.Configuration;
using Invokable.Factory;
using Invokable.Service;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Text;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInvokable(this IServiceCollection services, Action<IInvokableConfigurationBuilder>? configure = null)
    {
        //TODO: Register Invokable services here
        services.AddSingleton<IJobFactory, JobFactory>();

        services.AddSingleton<IJobService, JobService>();

        services.AddSingleton<IJobTaskService, JobTaskService>();
        services.AddSingleton<IJobTaskExecutionService, JobTaskExecutionService>();
        services.AddSingleton<IJobExecutionConditionService, JobExecutionConditionService>();
        services.AddSingleton<IExecutionConditionGroup, ExecutionConditionGroup>();
        services.AddScoped<JobExecutionContextAccessor>();
        services.AddScoped<IJobExecutionContextAccessor>(provider => provider.GetRequiredService<JobExecutionContextAccessor>());

        var builder = new InvokableConfigurationBuilder(services);
        configure?.Invoke(builder);

        return services;
    }
}

