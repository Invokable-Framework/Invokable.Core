using Invokable.Conditions;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Service
{
    public interface IJobExecutionConditionService
    {
        Task<ExecutionConditionResult> CheckExecutionConditionsAsync(IJobExecutionContext context, CancellationToken cancellationToken = default);
    }
}
