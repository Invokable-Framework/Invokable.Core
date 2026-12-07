using Invokable.Conditions;
using Invokable.Pipeline;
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

    IInvokableConfigurationBuilder ExecutionMiddleware<TMiddleware>()
        where TMiddleware : class, IExecutionMiddleware;
}
