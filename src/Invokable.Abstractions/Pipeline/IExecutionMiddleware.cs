using System.Threading.Tasks;

namespace Invokable.Pipeline;

/// <summary>Represents the next asynchronous step in the execution pipeline.</summary>
public delegate Task AsyncExecutionDelegate();

/// <summary>Wraps job execution with asynchronous pre- and post-processing.</summary>
public interface IExecutionMiddleware
{
    /// <summary>Processes the pipeline context and optionally invokes the next step.</summary>
    /// <param name="context">The mutable context for the current execution.</param>
    /// <param name="next">The delegate that continues the pipeline and eventually invokes the job.</param>
    /// <returns>A task that completes when this middleware and all following steps have finished.</returns>
    Task InvokeAsync(IExecutionPipelineContext context, AsyncExecutionDelegate next);
}
