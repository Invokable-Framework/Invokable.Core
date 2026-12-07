using System;

namespace Invokable.Pipeline;

public delegate void ExecutionDelegate();

public interface IExecutionMiddleware
{
    void Invoke(IExecutionPipelineContext context, ExecutionDelegate next);
}