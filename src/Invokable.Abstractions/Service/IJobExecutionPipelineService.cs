using Invokable.Pipeline;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Service
{
    /// <summary>Runs the configured execution middleware around a terminal operation.</summary>
    public interface IJobExecutionPipelineService
    {
        /// <summary>Executes the pipeline for one job context.</summary>
        Task ExecuteAsync(IJobExecutionContext context, AsyncExecutionDelegate terminal, CancellationToken cancellationToken = default);
    }
}