using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Invokable.Pipeline;
using Microsoft.Extensions.Logging;

namespace Invokable.Service;

public sealed class JobExecutionPipelineService : IJobExecutionPipelineService
{
    private readonly IReadOnlyList<IExecutionMiddleware> middleware;
    private readonly ILogger<JobExecutionPipelineService> logger;

    public JobExecutionPipelineService(ILogger<JobExecutionPipelineService> logger, IEnumerable<IExecutionMiddleware> middleware)
    {
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        ArgumentNullException.ThrowIfNull(middleware);

        this.middleware = OrderMiddleware(middleware);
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
                    if (executionPipelineContext.IsStopped)
                    {
                        logger.LogDebug("Execution pipeline middleware {ExecutionMiddleware} attempted to continue a stopped pipeline.", current);
                        return;
                    }

                    if (nextCalled)
                    {
                        throw new InvalidOperationException($"Execution middleware '{current.GetType().Name}' called next more than once.");
                    }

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
                        throw new InvalidOperationException($"Execution middleware '{current.GetType().Name}' did not call next and did not stop the pipeline.");
                    }
                }
            };
        }

        next();
    }

    public async Task ExecuteAsync(IJobExecutionContext context, AsyncExecutionDelegate terminal, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(terminal);

        var executionPipelineContext = new ExecutionPipelineContext(context);

        AsyncExecutionDelegate next = terminal;

        for (var index = middleware.Count - 1; index >= 0; index--)
        {
            var current = middleware[index];
            var following = next;

            next = async () =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                var nextCalled = false;
                AsyncExecutionDelegate trackedNext = async () =>
                {
                    if (executionPipelineContext.IsStopped)
                    {
                        logger.LogDebug("Execution pipeline middleware {ExecutionMiddleware} attempted to continue a stopped pipeline.", current);
                        return;
                    }

                    if (nextCalled)
                    {
                        throw new InvalidOperationException($"Execution middleware '{current.GetType().Name}' called next more than once.");
                    }

                    nextCalled = true;
                    await following();
                };

                try
                {
                    if (current is IAsyncExecutionMiddleware asyncMiddleware)
                    {
                        await asyncMiddleware.InvokeAsync(executionPipelineContext, trackedNext);
                    }
                    else
                    {
                        current.Invoke(executionPipelineContext, () => trackedNext().GetAwaiter().GetResult());
                    }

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
                        throw new InvalidOperationException($"Execution middleware '{current.GetType().Name}' did not call next and did not stop the pipeline.");
                    }
                }
            };
        }

        await next();
    }

    private IReadOnlyList<IExecutionMiddleware> OrderMiddleware(IEnumerable<IExecutionMiddleware> registeredMiddleware)
    {
        var middleware = registeredMiddleware.ToArray();
        if (middleware.Any(item => item is null))
        {
            throw new ArgumentException("The middleware collection cannot contain null entries.", nameof(registeredMiddleware));
        }

        logger.LogDebug("Ordering {MiddlewareCount} execution middleware components.", middleware.Length);

        var middlewareByType = middleware
            .Select((item, index) => new { item, index })
            .GroupBy(item => item.item.GetType())
            .ToDictionary(group => group.Key, group => group.ToArray());

        var dependencies = new HashSet<int>[middleware.Length];
        var hasOrderingAttribute = new bool[middleware.Length];
        var isDependencyTarget = new bool[middleware.Length];

        for (var index = 0; index < middleware.Length; index++)
        {
            dependencies[index] = new HashSet<int>();

            var attributes = middleware[index]
                .GetType()
                .GetCustomAttributes<ExecutionMiddlewareAfterAttribute>();

            foreach (var attribute in attributes)
            {
                hasOrderingAttribute[index] = true;

                logger.LogDebug("Execution middleware {Middleware} depends on {Dependency}.", middleware[index].GetType().Name, attribute.MiddlewareType.Name);

                if (!middlewareByType.TryGetValue(attribute.MiddlewareType, out var dependencyInstances))
                {
                    throw new InvalidOperationException($"Middleware '{middleware[index].GetType().Name}' depends on '{attribute.MiddlewareType.Name}', but it is not registered.");
                }

                foreach (var dependency in dependencyInstances)
                {
                    if (dependency.index == index)
                    {
                        throw new InvalidOperationException($"Middleware '{middleware[index].GetType().Name}' cannot depend on itself.");
                    }

                    dependencies[index].Add(dependency.index);
                    isDependencyTarget[dependency.index] = true;
                }
            }
        }

        var remaining = new HashSet<int>(Enumerable.Range(0, middleware.Length));
        var ordered = new List<IExecutionMiddleware>(middleware.Length);

        while (remaining.Count > 0)
        {
            var nextIndex = remaining
                .Where(index => dependencies[index].All(dependency => !remaining.Contains(dependency)))
                .OrderByDescending(index => isDependencyTarget[index])
                .ThenByDescending(index => hasOrderingAttribute[index])
                .ThenBy(index => index)
                .Cast<int?>()
                .FirstOrDefault();

            if (!nextIndex.HasValue)
            {
                var cycle = string.Join(
                    ", ",
                    remaining.Select(index => middleware[index].GetType().Name));

                throw new InvalidOperationException($"A cycle was detected in execution middleware dependencies: {cycle}.");
            }

            remaining.Remove(nextIndex.Value);
            ordered.Add(middleware[nextIndex.Value]);

            logger.LogDebug("Selected execution middleware {Middleware} at pipeline position {Position}.", middleware[nextIndex.Value].GetType().Name, ordered.Count);
        }

        logger.LogDebug("Execution middleware order: {MiddlewareOrder}.", string.Join(" -> ", ordered.Select(item => item.GetType().Name)));

        return ordered;
    }
}