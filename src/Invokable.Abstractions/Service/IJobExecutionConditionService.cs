using Invokable.Conditions;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Service
{
    public interface IJobExecutionConditionService
    {
        ExecutionConditionResult CheckExecutionConditions(IJobExecutionContext context);

        Task<ExecutionConditionResult> CheckExecutionConditionsAsync(IJobExecutionContext context, CancellationToken cancellationToken = default);
    }
}
