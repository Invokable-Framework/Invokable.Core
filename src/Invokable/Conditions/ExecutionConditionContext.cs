using System;
using System.Collections.Generic;
using System.Text;

namespace Invokable.Conditions
{
    /// <summary>Default context passed to execution conditions.</summary>
    public class ExecutionConditionContext : IExecutionConditionContext
    {
        /// <summary>Creates a condition context for an execution.</summary>
        /// <param name="jobExecutionContext">The job context made available to conditions.</param>
        public ExecutionConditionContext(IJobExecutionContext jobExecutionContext)
        {
            JobExecutionContext = jobExecutionContext;
        }

        /// <inheritdoc />
        public ExecutionConditionResult Result { get; private set; } = ExecutionConditionResult.Ready;

        /// <inheritdoc />
        public IJobExecutionContext JobExecutionContext { get; }

        /// <inheritdoc />
        /// <param name="reason">The explanation stored in the not-ready result.</param>
        public void SetNotReady(string reason)
        {
            Result = new ExecutionConditionResult(ExecutionConditionStatus.NotReady, reason);
        }
    }
}
