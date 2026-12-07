using System;
using System.Collections.Generic;
using System.Text;

namespace Invokable.Conditions
{
    public interface IExecutionConditionGroup
    {
        void CheckExecutionConditions(IExecutionConditionContext context);
    }

    public interface IExecutionConditionGroup<T> : IExecutionConditionGroup
        where T : IExecutionCondition
    {
        T[] ExecutionConditions { get; }
    }
}
