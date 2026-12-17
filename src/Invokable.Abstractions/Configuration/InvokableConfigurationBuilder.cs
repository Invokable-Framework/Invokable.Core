using Invokable.Conditions;
using Invokable.Exceptions;
using Invokable.Factory;
using Invokable.Pipeline;
using Invokable.Module;
using Invokable.Observability;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;

namespace Invokable.Configuration;

/// <summary>Default implementation that records Invokable registrations in an <see cref="IServiceCollection"/>.</summary>
/// <remarks>Configuration is applied by the dependency-injection container when the corresponding services are resolved.</remarks>
public class InvokableConfigurationBuilder : IInvokableConfigurationBuilder
{
    private readonly IServiceCollection services;
    private readonly Dictionary<object, object?> features = new Dictionary<object, object?>();
    private JobDescriptionCollection? jobDescriptionCollection;

    /// <summary>Gets the global feature descriptions attached to the builder.</summary>
    public IReadOnlyDictionary<object, object?> Features => features;

    /// <summary>Creates a configuration builder for the supplied service collection.</summary>
    /// <param name="services">The collection receiving Invokable registrations.</param>
    public InvokableConfigurationBuilder(IServiceCollection services)
    {
        this.services = services;
    }

    /// <inheritdoc />
    public IInvokableConfigurationBuilder AddFeature<TFeature>(TFeature feature)
    {
        features[typeof(TFeature)] = feature;
        return this;
    }

    /// <inheritdoc />
    /// <param name="configure">A callback that registers job descriptions in the supplied collection.</param>
    /// <returns>This builder instance.</returns>
    public IInvokableConfigurationBuilder ConfigureJobs(Action<JobDescriptionCollection> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        if (jobDescriptionCollection is null)
        {
            jobDescriptionCollection = new JobDescriptionCollection();
            services.AddSingleton(jobDescriptionCollection);
        }

        configure(jobDescriptionCollection);

        return this;
    }

    /// <inheritdoc />
    /// <param name="configure">An optional callback that configures the cache options; without a limit the cache is unlimited.</param>
    /// <returns>This builder instance.</returns>
    public IInvokableConfigurationBuilder ConfigureJobTaskCache(Action<JobTaskCacheOptions>? configure = null)
    {
        var options = new JobTaskCacheOptions();
        configure?.Invoke(options);

        services.AddSingleton(options);

        return this;
    }

    /// <inheritdoc />
    /// <typeparam name="TExecutionCondition">The condition implementation to register.</typeparam>
    /// <returns>This builder instance.</returns>
    public IInvokableConfigurationBuilder AddExecutionCondition<TExecutionCondition>()
        where TExecutionCondition : class, IExecutionCondition
    {
        services.AddSingleton<IExecutionCondition, TExecutionCondition>();

        return this;
    }

    /// <inheritdoc />
    /// <typeparam name="TExecutionConditionGroup">The condition-group implementation to register.</typeparam>
    /// <returns>This builder instance.</returns>
    public IInvokableConfigurationBuilder AddExecutionConditionGroup<TExecutionConditionGroup>()
        where TExecutionConditionGroup : class, IExecutionConditionGroup
    {
        services.AddSingleton<IExecutionConditionGroup, TExecutionConditionGroup>();

        return this;
    }

    /// <inheritdoc />
    /// <typeparam name="TMiddleware">The middleware implementation to register.</typeparam>
    /// <returns>This builder instance.</returns>
    public IInvokableConfigurationBuilder AddExecutionMiddleware<TMiddleware>()
        where TMiddleware : class, IExecutionMiddleware
    {
        services.AddSingleton<IExecutionMiddleware, TMiddleware>();

        return this;
    }

    /// <inheritdoc />
    /// <typeparam name="T">The feature-factory implementation to register.</typeparam>
    /// <returns>This builder instance.</returns>
    public IInvokableConfigurationBuilder AddJobFeatureFactory<T>()
        where T : class, IJobFeatureFactory
    {
        services.AddSingleton<IJobFeatureFactory, T>();
        return this;
    }

    /// <inheritdoc />
    /// <typeparam name="TEvent">The event type handled by the handler.</typeparam>
    /// <typeparam name="THandler">The handler implementation to register.</typeparam>
    /// <returns>This builder instance.</returns>
    public IInvokableConfigurationBuilder AddEventHandler<TEvent, THandler>()
        where TEvent : IInvokableEvent
        where THandler : class, IInvokableEventHandler<TEvent>
    {
        services.AddSingleton<IInvokableEventHandler<TEvent>, THandler>();
        services.AddSingleton(new InvokableEventHandlerDescriptor(typeof(TEvent), typeof(THandler)));
        return this;
    }

    /// <inheritdoc />
    /// <typeparam name="TModule">The module type to instantiate and configure.</typeparam>
    /// <returns>This builder instance.</returns>
    /// <exception cref="Invokable.Exceptions.InvokableConfigurationException">Thrown when module configuration fails.</exception>
    public IInvokableConfigurationBuilder AddInvokableModule<TModule>()
        where TModule : class, IInvokableModule, new()
        => AddInvokableModule<TModule>(null);

    /// <inheritdoc />
    /// <typeparam name="TModule">The module type to instantiate and configure.</typeparam>
    /// <param name="configure">An optional callback that configures the module instance before the module is applied.</param>
    /// <returns>This builder instance.</returns>
    /// <exception cref="Invokable.Exceptions.InvokableConfigurationException">Thrown when module configuration fails.</exception>
    public IInvokableConfigurationBuilder AddInvokableModule<TModule>(Action<TModule>? configure)
        where TModule : class, IInvokableModule, new()
    {
        var module = new TModule();
        configure?.Invoke(module);

        try
        {
            module.ConfigureServices(services);
            module.Configure(this);
        }
        catch (Exception exception) when (exception is not InvokableConfigurationException)
        {
            throw new InvokableConfigurationException($"Invokable module '{module.Name}' could not be configured.", exception);
        }

        services.AddSingleton(module);
        services.AddSingleton(new InvokableModuleRegistration(module));

        return this;
    }
}