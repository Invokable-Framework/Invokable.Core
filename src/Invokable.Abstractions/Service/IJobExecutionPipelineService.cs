using Invokable.Pipeline;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Service
{
    public interface IJobExecutionPipelineService
    {
        Task ExecuteAsync(IJobExecutionContext context, AsyncExecutionDelegate terminal, CancellationToken cancellationToken = default);
    }
}