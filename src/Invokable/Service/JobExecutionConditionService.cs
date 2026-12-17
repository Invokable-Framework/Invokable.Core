using Invokable.Conditions;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Service
{
    /// <summary>Default service for evaluating execution condition groups.</summary>
    public class JobExecutionConditionService : IJobExecutionConditionService, IExecutionConditionCatalog
    {
        private readonly ILogger<JobExecutionConditionService> logger;

        /// <summary>Creates a condition service for the supplied condition groups.</summary>
        /// <param name="logger">The logger used for evaluation diagnostics.</param>
        /// <param name="conditionGroups">The groups evaluated before a job starts.</param>
        public JobExecutionConditionService(ILogger<JobExecutionConditionService> logger, IEnumerable<IExecutionConditionGroup> conditionGroups)
        {
            this.logger = logger;
            ConditionGroups = conditionGroups?.ToArray() ?? throw new ArgumentNullException(nameof(conditionGroups));
        }

        /// <inheritdoc />
        public IReadOnlyCollection<IExecutionConditionGroup> ConditionGroups { get; }

        /// <inheritdoc />
        /// <param name="context">The job context passed to each condition group.</param>
        /// <param name="cancellationToken">A token that can cancel condition processing.</param>
        /// <returns>The combined condition result.</returns>
        public async Task<ExecutionConditionResult> CheckExecutionConditionsAsync(IJobExecutionContext context, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var executionConditionContext = new ExecutionConditionContext(context);
            var totalStopwatch = Stopwatch.StartNew();

            try
            {
                foreach (var executionConditionGroup in ConditionGroups)
                {
                    logger.LogDebug("Processing execution condition group {ExecutionConditionGroup}.", executionConditionGroup.GetType().Name);
                    var groupStopwatch = Stopwatch.StartNew();

                    try
                    {
                        await executionConditionGroup.CheckExecutionConditionsAsync(executionConditionContext, cancellationToken);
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
                    finally
                    {
                        logger.LogDebug("Execution condition group {ExecutionConditionGroup} ended in {ElapsedMilliseconds} ms.", executionConditionGroup.GetType().Name, groupStopwatch.ElapsedMilliseconds);
                    }

                    if (executionConditionContext.Result.Status == ExecutionConditionStatus.NotReady)
                    {
                        break;
                    }
                }

                return executionConditionContext.Result;
            }
            finally
            {
                logger.LogDebug("Execution conditions ended in {ElapsedMilliseconds} ms.", totalStopwatch.ElapsedMilliseconds);
            }
        }
    }
}
