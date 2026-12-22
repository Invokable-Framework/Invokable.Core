using Invokable.Conditions;
using Invokable.Configuration;
using Invokable.Factory;
using Invokable.Configuration.Module;
using Invokable.Pipeline;
using Invokable.Service;
using Invokable.Storages;
using Invokable.Observability;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

/// <summary>Registers Invokable.Core in a service collection.</summary>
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
                serviceProvider.GetRequiredService<IJobTaskService>(),
                serviceProvider.GetService<IJobFeatureStore>(),
                serviceProvider.GetService<IJobDefinitionStore>(),
                serviceProvider.GetService<IInvokableModuleManager>(),
                serviceProvider);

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

        services.AddSingleton<JobTaskFactory>();
        services.AddSingleton<IJobTaskService>(serviceProvider => new JobTaskService(
            serviceProvider.GetRequiredService<ILogger<JobTaskService>>(),
            serviceProvider.GetRequiredService<IJobTaskExecutionService>(),
            serviceProvider.GetService<IInvokableEventPublisher>(),
            serviceProvider.GetRequiredService<IJobTaskJournalService>(),
            serviceProvider.GetService<JobTaskCacheOptions>() ?? new JobTaskCacheOptions(),
            serviceProvider.GetService<IJobTaskStore>(),
            serviceProvider.GetRequiredService<JobTaskFactory>()));
        services.AddSingleton<IJobTaskExecutionService>(serviceProvider => new JobTaskExecutionService(
            serviceProvider.GetRequiredService<ILogger<JobTaskExecutionService>>(),
            serviceProvider.GetRequiredService<IServiceScopeFactory>(),
            serviceProvider.GetRequiredService<IJobExecutionConditionService>(),
            serviceProvider.GetRequiredService<IJobExecutionPipelineService>(),
            serviceProvider.GetRequiredService<IJobTargetObjectCacheService>(),
            serviceProvider.GetRequiredService<IJobQueueService>(),
            serviceProvider.GetRequiredService<IJobTaskJournalService>(),
            serviceProvider.GetService<IHostApplicationLifetime>(),
            serviceProvider.GetService<IInvokableEventPublisher>(),
            serviceProvider.GetService<IJobTaskStore>(),
            serviceProvider.GetRequiredService<JobTaskFactory>()));
        services.AddSingleton<IJobTaskJournalService>(serviceProvider => new JobTaskJournalService(
            serviceProvider.GetService<ILogger<JobTaskJournalService>>(),
            serviceProvider.GetService<IInvokableEventPublisher>(),
            serviceProvider.GetService<IJobTaskJournalStore>()));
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
        builder.DiscoverModules();

        services.AddSingleton<JobFeatureServiceFactory>();
        services.AddSingleton<GlobalFeatureServiceFactory>();
        services.TryAddSingleton<IReadOnlyDictionary<object, object?>>(builder.Features);
        services.TryAddSingleton<IJobFeatureService>(serviceProvider => serviceProvider.GetRequiredService<JobFeatureServiceFactory>().CreateService(
            serviceProvider.GetServices<JobDescriptionCollection>().SelectMany(collection => collection.ReadAll()).ToArray(),
            serviceProvider.GetService<ILogger<JobFeatureService>>()));
        services.TryAddSingleton<IGlobalFeatureService>(serviceProvider => serviceProvider.GetRequiredService<GlobalFeatureServiceFactory>().CreateService(
            serviceProvider.GetRequiredService<IReadOnlyDictionary<object, object?>>(),
            serviceProvider.GetService<ILogger<GlobalFeatureService>>()));

        services.TryAddSingleton<IGlobalFeatureService>(serviceProvider => serviceProvider.GetRequiredService<GlobalFeatureServiceFactory>().CreateService(
            serviceProvider.GetRequiredService<IReadOnlyDictionary<object, object?>>(),
            serviceProvider.GetService<ILogger<GlobalFeatureService>>()));

        // The startup pipeline runs last: materialize, restore the persisted state, call the module callbacks.
        services.AddHostedService<InvokableStartupService>();

        return services;
    }

}

