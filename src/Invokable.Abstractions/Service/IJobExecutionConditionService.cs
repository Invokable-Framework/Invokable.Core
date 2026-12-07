using Invokable.Conditions;
using System;
using System.Collections.Generic;
using System.Text;

namespace Invokable.Service
{
    public interface IJobExecutionConditionService
    {
        ExecutionConditionResult CheckExecutionConditions(IJobExecutionContext context);
    }
}
