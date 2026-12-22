using Invokable.Conditions;
using Invokable.Factory;
using Invokable.Pipeline;
using Invokable.Observability;
using Microsoft.Extensions.DependencyInjection;
using System;
using Invokable.Configuration.Module;

namespace Invokable.Configuration;

/// <summary>Registers jobs and extension components for Invokable.Core.</summary>
/// <remarks>The builder records registrations in the application's service collection. It does not execute jobs while configuration is being built.</remarks>
public interface IInvokableConfigurationBuilder
{
    /// <summary>Configures the job descriptions that are materialized into the job service at startup.</summary>
    /// <param name="configure">A callback that registers job descriptions in the supplied collection.</param>
    /// <returns>The same builder, allowing additional registrations to be chained.</returns>
    IInvokableConfigurationBuilder ConfigureJobs(Action<JobDescriptionCollection> configure);

    /// <summary>Configures the in-memory cache of job tasks.</summary>
    /// <param name="configure">An optional callback that configures the cache options; without a limit the cache is unlimited.</param>
    /// <returns>The same builder, allowing additional registrations to be chained.</returns>
    IInvokableConfigurationBuilder ConfigureJobTaskCache(Action<JobTaskCacheOptions>? configure = null);

    /// <summary>Gets the global feature descriptions attached to the builder; extension libraries hang their application-wide configuration here.</summary>
    IReadOnlyDictionary<object, object?> Features { get; }

    /// <summary>Attaches a global feature description to the builder; the type of the feature identifies it.</summary>
    /// <typeparam name="TFeature">The type identifying the feature.</typeparam>
    /// <param name="feature">The feature description.</param>
    /// <returns>The same builder, allowing additional registrations to be chained.</returns>
    IInvokableConfigurationBuilder AddFeature<TFeature>(TFeature feature);

    /// <summary>Registers a condition that can prevent a job from starting.</summary>
    /// <typeparam name="TExecutionCondition">The condition implementation type.</typeparam>
    /// <returns>The same builder.</returns>
    IInvokableConfigurationBuilder AddExecutionCondition<TExecutionCondition>()
       where TExecutionCondition : class, IExecutionCondition;

    /// <summary>Registers a group that evaluates one or more execution conditions.</summary>
    /// <typeparam name="TExecutionConditionGroup">The condition-group implementation type.</typeparam>
    /// <returns>The same builder.</returns>
    IInvokableConfigurationBuilder AddExecutionConditionGroup<TExecutionConditionGroup>()
        where TExecutionConditionGroup : class, IExecutionConditionGroup;

    /// <summary>Registers middleware that wraps the target invocation.</summary>
    /// <typeparam name="TMiddleware">The middleware implementation type.</typeparam>
    /// <returns>The same builder.</returns>
    IInvokableConfigurationBuilder AddExecutionMiddleware<TMiddleware>()
        where TMiddleware : class, IExecutionMiddleware;

    /// <summary>Registers a factory that creates job features from feature descriptions.</summary>
    /// <typeparam name="T">The feature-factory implementation type.</typeparam>
    /// <returns>The same builder.</returns>
    IInvokableConfigurationBuilder AddJobFeatureFactory<T>()
        where T : class, IJobFeatureFactory;

    /// <summary>Registers a handler for a typed event.</summary>
    /// <typeparam name="TEvent">The event type handled by the handler.</typeparam>
    /// <typeparam name="THandler">The handler implementation type.</typeparam>
    /// <returns>The same builder.</returns>
    IInvokableConfigurationBuilder AddEventHandler<TEvent, THandler>()
        where TEvent : IInvokableEvent
        where THandler : class, IInvokableEventHandler<TEvent>;

    /// <summary>Runs a callback against the service collection of the application; extensions register their own services through it.</summary>
    /// <param name="configure">The callback that receives the service collection.</param>
    /// <returns>The same builder.</returns>
    void ConfigureServices(Action<IServiceCollection> configure);

    /// <summary>Creates, registers, and configures a module explicitly.</summary>
    /// <typeparam name="TModule">The module type, which must have a public parameterless constructor.</typeparam>
    /// <returns>The same builder.</returns>
    IInvokableConfigurationBuilder AddInvokableModule<TModule>()
        where TModule : class, IInvokableModule, new();

    /// <summary>Creates, registers, and configures a module explicitly, with an optional configuration callback for the module instance.</summary>
    /// <typeparam name="TModule">The module type, which must have a public parameterless constructor.</typeparam>
    /// <param name="configure">An optional callback that configures the module instance before the module is applied.</param>
    /// <returns>The same builder.</returns>
    IInvokableConfigurationBuilder AddInvokableModule<TModule>(Action<TModule>? configure)
        where TModule : class, IInvokableModule, new();
}
