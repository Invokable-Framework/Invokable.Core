using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Conditions
{
    public interface IExecutionConditionGroup
    {
        Task CheckExecutionConditionsAsync(IExecutionConditionContext context, CancellationToken cancellationToken = default);
    }

    public interface IExecutionConditionGroup<T> : IExecutionConditionGroup
        where T : IExecutionCondition
    {
        T[] ExecutionConditions { get; }
    }
}
