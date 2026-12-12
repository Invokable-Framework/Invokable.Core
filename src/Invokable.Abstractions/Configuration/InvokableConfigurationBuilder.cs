using Invokable.Conditions;
using Invokable.Exceptions;
using Invokable.Factory;
using Invokable.Pipeline;
using Invokable.Service;
using Invokable.Module;
using Invokable.Observability;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reflection;
using System.Text;

namespace Invokable.Configuration;

/// <summary>Default implementation that records Invokable registrations in an <see cref="IServiceCollection"/>.</summary>
/// <remarks>Configuration is applied by the dependency-injection container when the corresponding services are resolved.</remarks>
public class InvokableConfigurationBuilder : IInvokableConfigurationBuilder
{
    private readonly IServiceCollection services;

    /// <summary>Creates a configuration builder for the supplied service collection.</summary>
    /// <param name="services">The collection receiving Invokable registrations.</param>
    public InvokableConfigurationBuilder(IServiceCollection services)
    {
        this.services = services;
    }

    /// <inheritdoc />
    /// <param name="jobDescription">The description that will be used to create the job.</param>
    /// <returns>This builder instance.</returns>
    public IInvokableConfigurationBuilder AddJob(JobDescription jobDescription)
    {
        services.Configure<IJobService>(jobService => jobService.Add(jobDescription));

        return this;
    }

    /// <inheritdoc />
    /// <typeparam name="T">The target-object type used by the selector.</typeparam>
    /// <param name="targetDelegate">Selects the target method without invoking it.</param>
    /// <param name="configure">Optional configuration applied to the generated description.</param>
    /// <returns>This builder instance.</returns>
    public IInvokableConfigurationBuilder AddJob<T>(Func<T, Delegate> targetDelegate, Action<IJobDescriptionBuilder>? configure = null)
    {
        services.Configure<IJobService>(jobService => jobService.Add<T>(targetDelegate, configure));

        return this;
    }

    /// <inheritdoc />
    /// <param name="targetDelegate">The delegate whose method and target object define the job.</param>
    /// <param name="configure">Optional configuration applied to the generated description.</param>
    /// <returns>This builder instance.</returns>
    public IInvokableConfigurationBuilder AddJob(Delegate targetDelegate, Action<IJobDescriptionBuilder>? configure = null)
    {
        services.Configure<IJobService>(jobService => jobService.Add(targetDelegate, configure));

        return this;
    }

    /// <inheritdoc />
    /// <typeparam name="T">The target-object type referenced by the expression.</typeparam>
    /// <param name="targetDelegate">An expression identifying the target method.</param>
    /// <param name="configure">Optional configuration applied to the generated description.</param>
    /// <returns>This builder instance.</returns>
    public IInvokableConfigurationBuilder AddJob<T>(Expression<Func<T, Delegate>> targetDelegate, Action<IJobDescriptionBuilder>? configure = null)
    {
        services.Configure<IJobService>(jobService => jobService.Add<T>(targetDelegate, configure));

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
    {
        var module = new TModule();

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