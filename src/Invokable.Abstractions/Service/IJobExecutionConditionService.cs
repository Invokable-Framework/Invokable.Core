using Invokable.Conditions;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Service
{
    /// <summary>Evaluates the configured execution condition groups.</summary>
    public interface IJobExecutionConditionService
    {
        /// <summary>Checks whether the job may proceed.</summary>
        Task<ExecutionConditionResult> CheckExecutionConditionsAsync(IJobExecutionContext context, CancellationToken cancellationToken = default);
    }
}
