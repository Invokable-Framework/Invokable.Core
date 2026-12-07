using System;
using System.Collections.Generic;
using System.Linq;
using Invokable.Pipeline;
using Microsoft.Extensions.Logging;

namespace Invokable.Service;

public sealed class JobExecutionPipelineService : IJobExecutionPipelineService
{
    private readonly IReadOnlyList<IExecutionMiddleware> middleware;
    private readonly ILogger<JobExecutionPipelineService> logger;

    public JobExecutionPipelineService(IEnumerable<IExecutionMiddleware> middleware, ILogger<JobExecutionPipelineService> logger)
    {
        this.middleware = middleware.ToArray();
        this.logger = logger;
    }

    public void Execute(IJobExecutionContext context, ExecutionDelegate terminal)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(terminal);

        var executionPipelineContext = new ExecutionPipelineContext(context);

        var next = () => terminal();

        for (var index = middleware.Count - 1; index >= 0; index--)
        {
            var current = middleware[index];
            var following = next;

            next = () =>
            {
                var nextCalled = false;
                ExecutionDelegate trackedNext = () =>
                {
                    nextCalled = true;
                    following();
                };

                try
                {
                    current.Invoke(executionPipelineContext, trackedNext);

                    logger.LogDebug("Executing execution pipeline middleware {ExecutionMiddleware}.", current);
                }
                finally
                {
                    if (executionPipelineContext.IsStopped)
                    {
                        logger.LogDebug("Execution pipeline middleware {ExecutionMiddleware} stopped the pipeline: {StopMessage}.", current, executionPipelineContext.StopMessage);
                    }
                    else if (!nextCalled)
                    {
                        logger.LogWarning("Execution pipeline middleware {ExecutionMiddleware} did not call next.", current);
                    }
                }
            };
        }

        next();
    }
}