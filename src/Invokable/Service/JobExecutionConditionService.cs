using Invokable.Conditions;
using Microsoft.Extensions.Logging;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Service
{
    public class JobExecutionConditionService : IJobExecutionConditionService
    {
        private readonly IEnumerable<IExecutionConditionGroup> conditionGroups;
        private readonly ILogger<JobExecutionConditionService> logger;

        public JobExecutionConditionService(ILogger<JobExecutionConditionService> logger, IEnumerable<IExecutionConditionGroup> conditionGroups)
        {
            this.logger = logger;
            this.conditionGroups = conditionGroups;
        }

        public ExecutionConditionResult CheckExecutionConditions(IJobExecutionContext context)
        {
            var executionConditionContext = new ExecutionConditionContext(context);

            foreach (var executionConditionGroup in conditionGroups)
            {
                logger.LogDebug("Checking execution conditions group {ExecutionConditionGroup}.", executionConditionGroup);

                try
                {
                    executionConditionGroup.CheckExecutionConditions(executionConditionContext);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "An error occurred while checking execution conditions group {ExecutionConditionGroup}.", executionConditionGroup);
                    executionConditionContext.SetNotReady($"An error occurred while checking execution conditions group {executionConditionGroup}.");
                    break;
                }

                if (executionConditionContext.Result.Status == ExecutionConditionStatus.NotReady)
                {
                    break;
                }
            }

            return executionConditionContext.Result;
        }

        public Task<ExecutionConditionResult> CheckExecutionConditionsAsync(IJobExecutionContext context, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(CheckExecutionConditions(context));
        }
    }
}
