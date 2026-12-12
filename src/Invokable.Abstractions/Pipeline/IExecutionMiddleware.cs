using System;
using System.Threading.Tasks;

namespace Invokable.Pipeline;

public delegate void ExecutionDelegate();
public delegate Task AsyncExecutionDelegate();

public interface IExecutionMiddleware
{
    void Invoke(IExecutionPipelineContext context, ExecutionDelegate next);
}

public interface IAsyncExecutionMiddleware : IExecutionMiddleware
{
    Task InvokeAsync(IExecutionPipelineContext context, AsyncExecutionDelegate next);

    void IExecutionMiddleware.Invoke(IExecutionPipelineContext context, ExecutionDelegate next) =>
        InvokeAsync(context, () =>
        {
            next();
            return Task.CompletedTask;
        }).GetAwaiter().GetResult();
}
