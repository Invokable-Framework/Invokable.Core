using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Conditions
{
    public interface IExecutionCondition
    {
        Task CheckConditionAsync(IExecutionConditionContext jobExecutionContext, CancellationToken cancellationToken = default);
    }
}
