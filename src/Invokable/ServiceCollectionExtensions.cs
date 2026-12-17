using Invokable;
using Invokable.Conditions;
using Invokable.Configuration;
using Invokable.Factory;
using Invokable.Module;
using Invokable.Pipeline;
using Invokable.Service;
using Invokable.Observability;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;

public static class ServiceCollectionExtensions
{
    /// <summary>Registers Invokable.Core and applies the supplied configuration.</summary>
    /// <param name="services">The application service collection.</param>
    /// <param name="configure">An optional callback for jobs and extension registrations.</param>
    /// <returns>The same service collection for fluent composition.</returns>
    public static IServiceCollection AddInvokable(this IServiceCollection services, Action<IInvokableConfigurationBuilder>? configure = null)
    {
        //TODO: Register Invokable services here
        services.AddSingleton<IJobFactory, JobFactory>();
        services.AddSingleton<IJobQueueService, JobQueueService>();

        services.AddSingleton<IJobService>(serviceProvider =>
        {
            var jobService = new JobService(
                serviceProvider.GetRequiredService<ILogger<JobService>>(),
                serviceProvider.GetRequiredService<IJobFactory>(),
                serviceProvider.GetRequiredService<IJobTaskService>());

            // Job descriptions registered through ConfigureJobs are materialized into the job service at startup.
            foreach (var jobDescriptionCollection in serviceProvider.GetServices<JobDescriptionCollection>())
            {
                foreach (var jobDescription in jobDescriptionCollection.ReadAll())
                {
                    jobService.Add(jobDescription);
                }
            }

            return jobService;
        });

        services.AddSingleton<IJobTaskService>(serviceProvider => new JobTaskService(
            serviceProvider.GetRequiredService<ILogger<JobTaskService>>(),
            serviceProvider.GetRequiredService<IJobTaskExecutionService>(),
            serviceProvider.GetService<IInvokableEventPublisher>(),
            serviceProvider.GetRequiredService<IJobTaskJournalService>(),
            serviceProvider.GetService<JobTaskCacheOptions>() ?? new JobTaskCacheOptions()));
        services.AddSingleton<IJobTaskExecutionService, JobTaskExecutionService>();
        services.AddSingleton<IJobTaskJournalService, JobTaskJournalService>();
        services.AddSingleton<IJobTargetObjectCacheService, JobTargetObjectCacheService>();
        services.AddSingleton<IInvokableEventPublisher, InvokableEventPublisher>();
        services.AddSingleton<IInvokableEventCatalog>(serviceProvider =>
            (IInvokableEventCatalog)serviceProvider.GetRequiredService<IInvokableEventPublisher>());
        services.TryAddSingleton<IInvokableModuleManager, InvokableModuleManager>();
        services.AddSingleton<IJobExecutionConditionService, JobExecutionConditionService>();
        services.AddSingleton<IExecutionConditionCatalog>(serviceProvider =>
            (IExecutionConditionCatalog)serviceProvider.GetRequiredService<IJobExecutionConditionService>());
        services.AddSingleton<IJobExecutionPipelineService, JobExecutionPipelineService>();
        services.AddSingleton<IExecutionPipelineCatalog>(serviceProvider =>
            (IExecutionPipelineCatalog)serviceProvider.GetRequiredService<IJobExecutionPipelineService>());
        services.AddSingleton<IExecutionConditionGroup, ExecutionConditionGroup>();

        var builder = new InvokableConfigurationBuilder(services);
        configure?.Invoke(builder);

        return services;
    }

}

