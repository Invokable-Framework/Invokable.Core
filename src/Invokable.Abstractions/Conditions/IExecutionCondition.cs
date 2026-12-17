using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Conditions
{
    /// <summary>Determines whether a job is allowed to execute.</summary>
    public interface IExecutionCondition
    {
        /// <summary>Checks the condition and may mark the context as not ready.</summary>
        /// <param name="jobExecutionContext">The condition context for the current job execution.</param>
        /// <param name="cancellationToken">A token that can stop condition evaluation.</param>
        /// <returns>A task that completes when the condition has been evaluated.</returns>
        Task CheckConditionAsync(IExecutionConditionContext jobExecutionContext, CancellationToken cancellationToken = default);
    }
}
