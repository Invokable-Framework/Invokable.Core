using Invokable.Conditions;
using Invokable.Factory;
using Invokable.Pipeline;
using Invokable.Module;
using Invokable.Observability;
using System.Linq.Expressions;

namespace Invokable.Configuration;

/// <summary>Registers jobs and extension components for Invokable.Core.</summary>
/// <remarks>The builder records registrations in the application's service collection. It does not execute jobs while configuration is being built.</remarks>
public interface IInvokableConfigurationBuilder
{
    /// <summary>Adds an existing job description to the application configuration.</summary>
    /// <param name="jobDescription">The description containing the target method and job options.</param>
    /// <returns>The same builder, allowing additional registrations to be chained.</returns>
    IInvokableConfigurationBuilder AddJob(JobDescription jobDescription);

    /// <summary>Adds a job whose target method is selected from a target-object delegate.</summary>
    /// <typeparam name="T">The target-object type used by the delegate selector.</typeparam>
    /// <param name="targetDelegate">A selector that identifies the method to invoke.</param>
    /// <param name="configure">Optional configuration for the generated job description.</param>
    /// <returns>The same builder, allowing additional registrations to be chained.</returns>
    IInvokableConfigurationBuilder AddJob<T>(Func<T, Delegate> targetDelegate, Action<IJobDescriptionBuilder>? configure = null);

    /// <summary>Adds a job from a delegate and uses the delegate target as the explicit target object.</summary>
    /// <param name="targetDelegate">The delegate whose method will be invoked.</param>
    /// <param name="configure">Optional configuration for the generated job description.</param>
    /// <returns>The same builder, allowing additional registrations to be chained.</returns>
    IInvokableConfigurationBuilder AddJob(Delegate targetDelegate, Action<IJobDescriptionBuilder>? configure = null);

    /// <summary>Adds a job whose target method is selected from an expression.</summary>
    /// <typeparam name="T">The target-object type referenced by the expression.</typeparam>
    /// <param name="targetDelegate">An expression identifying the target method without invoking it.</param>
    /// <param name="configure">Optional configuration for the generated job description.</param>
    /// <returns>The same builder, allowing additional registrations to be chained.</returns>
    IInvokableConfigurationBuilder AddJob<T>(Expression<Func<T, Delegate>> targetDelegate, Action<IJobDescriptionBuilder>? configure = null);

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

    /// <summary>Creates, registers, and configures a module explicitly.</summary>
    /// <typeparam name="TModule">The module type, which must have a public parameterless constructor.</typeparam>
    /// <returns>The same builder.</returns>
    IInvokableConfigurationBuilder AddInvokableModule<TModule>()
        where TModule : class, IInvokableModule, new();
}
