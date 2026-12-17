using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Conditions
{
    /// <summary>Defines a component that evaluates a set of execution conditions.</summary>
    public interface IExecutionConditionGroup
    {
        /// <summary>Evaluates the group and updates the supplied condition context.</summary>
        /// <param name="context">The context containing the current execution and result.</param>
        /// <param name="cancellationToken">A token that can cancel evaluation.</param>
        /// <returns>A task that completes when the group has finished evaluating.</returns>
        Task CheckExecutionConditionsAsync(IExecutionConditionContext context, CancellationToken cancellationToken = default);
    }

    /// <summary>Defines a condition group containing conditions of type <typeparamref name="T"/>.</summary>
    /// <typeparam name="T">The condition type held by the group.</typeparam>
    public interface IExecutionConditionGroup<T> : IExecutionConditionGroup
        where T : IExecutionCondition
    {
        /// <summary>Gets the conditions evaluated by the group.</summary>
        T[] ExecutionConditions { get; }
    }
}
