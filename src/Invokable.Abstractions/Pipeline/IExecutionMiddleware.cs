using System.Threading.Tasks;

namespace Invokable.Pipeline;

public delegate Task AsyncExecutionDelegate();

public interface IExecutionMiddleware
{
    Task InvokeAsync(IExecutionPipelineContext context, AsyncExecutionDelegate next);
}
