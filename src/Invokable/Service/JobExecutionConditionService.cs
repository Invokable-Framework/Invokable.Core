using Invokable.Conditions;
using Microsoft.Extensions.Logging;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Service
{
    public class JobExecutionConditionService : IJobExecutionConditionService, IExecutionConditionCatalog
    {
        private readonly ILogger<JobExecutionConditionService> logger;

        public JobExecutionConditionService(ILogger<JobExecutionConditionService> logger, IEnumerable<IExecutionConditionGroup> conditionGroups)
        {
            this.logger = logger;
            ConditionGroups = conditionGroups?.ToArray() ?? throw new ArgumentNullException(nameof(conditionGroups));
        }

        public IReadOnlyCollection<IExecutionConditionGroup> ConditionGroups { get; }

        public async Task<ExecutionConditionResult> CheckExecutionConditionsAsync(IJobExecutionContext context, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var executionConditionContext = new ExecutionConditionContext(context);

            foreach (var executionConditionGroup in ConditionGroups)
            {
                logger.LogDebug("Processing execution condition group {ExecutionConditionGroup}.", executionConditionGroup.GetType().Name);

                try
                {
                    await executionConditionGroup.CheckExecutionConditionsAsync(executionConditionContext, cancellationToken);
                    logger.LogDebug("Execution condition group {ExecutionConditionGroup} completed.", executionConditionGroup.GetType().Name);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "An error occurred while checking execution conditions group {ExecutionConditionGroup}.", executionConditionGroup.GetType().Name);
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
    }
}
