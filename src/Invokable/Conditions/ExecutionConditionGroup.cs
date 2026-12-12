using Microsoft.Extensions.Logging;

namespace Invokable.Conditions
{
    public class ExecutionConditionGroup : IExecutionConditionGroup<IExecutionCondition>
    {
        private readonly ILogger<ExecutionConditionGroup> logger;

        public ExecutionConditionGroup(ILogger<ExecutionConditionGroup> logger, IEnumerable<IExecutionCondition> conditions)
        {
            this.logger = logger;
            ExecutionConditions = conditions.ToArray();
        }

        public IExecutionCondition[] ExecutionConditions { get; }

        public async Task CheckExecutionConditionsAsync(IExecutionConditionContext context, CancellationToken cancellationToken = default)
        {
            foreach (var executionCondition in ExecutionConditions)
            {
                logger.LogDebug("Checking execution condition {ExecutionCondition}.", executionCondition);

                try
                {
                    await executionCondition.CheckConditionAsync(context, cancellationToken);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "An error occurred while checking execution condition {ExecutionCondition}.", executionCondition);
                    context.SetNotReady($"An error occurred while checking execution condition {executionCondition}.");
                    break;
                }

                if (context.Result.Status == ExecutionConditionStatus.NotReady)
                {
                    logger.LogDebug("Execution condition {ExecutionCondition} failed. Reason: {Reason}", executionCondition, context.Result.Message);
                    break;
                }
            }
        }
    }
}
