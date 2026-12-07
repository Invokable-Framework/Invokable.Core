using Invokable.Pipeline;

namespace Invokable.Service
{
    public interface IJobExecutionPipelineService
    {
        void Execute(IJobExecutionContext context, ExecutionDelegate terminal);
    }
}