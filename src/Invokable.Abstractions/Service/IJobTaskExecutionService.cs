using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Service
{
    public interface IJobTaskExecutionService
    {
        IJobTask Execute(IJob job);

        Task<IJobTask> ExecuteAsync(IJob job, CancellationToken cancellationToken = default);
    }
}
