using System;
using System.Collections.Generic;
using System.Text;

namespace Invokable.Conditions
{
    public class ExecutionConditionContext : IExecutionConditionContext
    {
        public ExecutionConditionContext(IJobExecutionContext jobExecutionContext)
        {
            JobExecutionContext = jobExecutionContext;
        }

        public ExecutionConditionResult Result { get; private set; } = ExecutionConditionResult.Ready;

        public IJobExecutionContext JobExecutionContext { get; }

        public void SetNotReady(string reason)
        {
            Result = new ExecutionConditionResult(ExecutionConditionStatus.NotReady, reason);
        }
    }
}
