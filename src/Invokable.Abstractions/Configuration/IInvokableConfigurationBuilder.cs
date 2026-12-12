using Invokable.Conditions;
using Invokable.Factory;
using Invokable.Pipeline;
using Invokable.Module;
using Invokable.Observability;
using System.Linq.Expressions;

namespace Invokable.Configuration;

public interface IInvokableConfigurationBuilder
{
    IInvokableConfigurationBuilder AddJob(JobDescription jobDescription);

    IInvokableConfigurationBuilder AddJob<T>(Func<T, Delegate> targetDelegate, Action<IJobDescriptionBuilder>? configure = null);

    IInvokableConfigurationBuilder AddJob(Delegate targetDelegate, Action<IJobDescriptionBuilder>? configure = null);

    IInvokableConfigurationBuilder AddJob<T>(Expression<Func<T, Delegate>> targetDelegate, Action<IJobDescriptionBuilder>? configure = null);

    IInvokableConfigurationBuilder AddExecutionCondition<TExecutionCondition>()
       where TExecutionCondition : class, IExecutionCondition;

    IInvokableConfigurationBuilder AddExecutionConditionGroup<TExecutionConditionGroup>()
        where TExecutionConditionGroup : class, IExecutionConditionGroup;

    IInvokableConfigurationBuilder AddExecutionMiddleware<TMiddleware>()
        where TMiddleware : class, IExecutionMiddleware;

    IInvokableConfigurationBuilder AddJobFeatureFactory<T>()
        where T : class, IJobFeatureFactory;

    IInvokableConfigurationBuilder AddEventHandler<TEvent, THandler>()
        where TEvent : IInvokableEvent
        where THandler : class, IInvokableEventHandler<TEvent>;

    IInvokableConfigurationBuilder AddInvokableModule<TModule>()
        where TModule : class, IInvokableModule, new();
}
