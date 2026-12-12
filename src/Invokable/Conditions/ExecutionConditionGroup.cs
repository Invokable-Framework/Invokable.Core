using Microsoft.Extensions.Logging;

namespace Invokable.Conditions
{
    /// <summary>Evaluates all registered conditions in one condition group.</summary>
    public class ExecutionConditionGroup : IExecutionConditionGroup<IExecutionCondition>
    {
        private readonly ILogger<ExecutionConditionGroup> logger;

        /// <summary>Creates a condition group from the registered conditions.</summary>
        /// <param name="logger">The logger used for condition diagnostics.</param>
        /// <param name="conditions">The conditions evaluated by the group.</param>
        public ExecutionConditionGroup(ILogger<ExecutionConditionGroup> logger, IEnumerable<IExecutionCondition> conditions)
        {
            this.logger = logger;
            ExecutionConditions = conditions.ToArray();
        }

        /// <inheritdoc />
        public IExecutionCondition[] ExecutionConditions { get; }

        /// <inheritdoc />
        /// <param name="context">The context updated by the contained conditions.</param>
        /// <param name="cancellationToken">A token that can cancel evaluation.</param>
        /// <returns>A task that completes after all conditions have been checked.</returns>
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
