using Invokable.Observability;
using Invokable.Pipeline;
using Microsoft.Extensions.Logging;
using Moq;

using Invokable.Service;
namespace Invokable.Test.Service;

public class JobExecutionPipelineServiceTests
{
    [Test]
    public async Task ExecuteAsync_invokes_middleware_and_terminal_in_order_for_async_middleware()
    {
        var calls = new List<string>();
        var service = CreateService(
            new RecordingMiddleware("first", calls),
            new RecordingMiddleware("second", calls));

        await service.ExecuteAsync(
            Mock.Of<IJobExecutionContext>(),
            () =>
            {
                calls.Add("terminal");
                return Task.CompletedTask;
            });

        Assert.That(calls, Is.EqualTo(new[]
        {
            "first-before",
            "second-before",
            "terminal",
            "second-after",
            "first-after"
        }));
    }

    [Test]
    public async Task ExecuteAsync_invokes_middleware_and_terminal_in_order()
    {
        var calls = new List<string>();
        var service = CreateService(
            new RecordingMiddleware("first", calls),
            new RecordingMiddleware("second", calls));

        await service.ExecuteAsync(
            Mock.Of<IJobExecutionContext>(),
            () =>
            {
                calls.Add("terminal");
                return Task.CompletedTask;
            });

        Assert.That(calls, Is.EqualTo(new[]
        {
            "first-before",
            "second-before",
            "terminal",
            "second-after",
            "first-after"
        }));
    }

    [Test]
    public async Task ExecuteAsync_does_not_invoke_terminal_when_middleware_stops_pipeline()
    {
        var terminalCalled = false;
        var service = CreateService(new StopMiddleware("blocked"));

        await service.ExecuteAsync(
            Mock.Of<IJobExecutionContext>(),
            () =>
            {
                terminalCalled = true;
                return Task.CompletedTask;
            });

        Assert.That(terminalCalled, Is.False);
    }

    [Test]
    public async Task ExecuteAsync_rejects_middleware_that_does_not_call_next()
    {
        var service = CreateService(new NoNextMiddleware());

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.ExecuteAsync(Mock.Of<IJobExecutionContext>(), () => Task.CompletedTask));

        Assert.That(exception!.Message, Does.Contain("did not call next"));
    }

    [Test]
    public async Task ExecuteAsync_does_not_warn_when_middleware_stops_pipeline()
    {
        var logger = new TestLogger<JobExecutionPipelineService>();
        var service = CreateServiceWithLogger(logger, new StopMiddleware("blocked"));

        await service.ExecuteAsync(Mock.Of<IJobExecutionContext>(), () => Task.CompletedTask);

        Assert.That(logger.Entries, Has.None.Matches<string>(entry =>
            entry!.Contains("did not call next", StringComparison.Ordinal)));
        Assert.That(logger.Entries, Has.Some.Matches<string>(entry =>
            entry!.Contains("stopped the pipeline", StringComparison.Ordinal)));
    }

    [Test]
    public async Task ExecuteAsync_does_not_continue_after_middleware_stops_pipeline()
    {
        var terminalCalled = false;
        var service = CreateService(new StopThenNextMiddleware("blocked"));

        await service.ExecuteAsync(
            Mock.Of<IJobExecutionContext>(),
            () =>
            {
                terminalCalled = true;
                return Task.CompletedTask;
            });

        Assert.That(terminalCalled, Is.False);
    }

    [Test]
    public async Task ExecuteAsync_rejects_middleware_that_calls_next_more_than_once()
    {
        var service = CreateService(new MultipleNextMiddleware());

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.ExecuteAsync(Mock.Of<IJobExecutionContext>(), () => Task.CompletedTask));

        Assert.That(exception!.Message, Does.Contain("more than once"));
    }

    [Test]
    public async Task ExecuteAsync_orders_middleware_by_after_dependencies()
    {
        var calls = new List<string>();
        var service = CreateService(
            new DependentMiddleware(calls),
            new RecordingMiddleware("unmarked", calls),
            new DependencyMiddleware(calls));

        await service.ExecuteAsync(Mock.Of<IJobExecutionContext>(), () =>
        {
            calls.Add("terminal");
            return Task.CompletedTask;
        });

        Assert.That(calls, Is.EqualTo(new[]
        {
            "dependency-before",
            "dependent-before",
            "unmarked-before",
            "terminal",
            "unmarked-after",
            "dependent-after",
            "dependency-after"
        }));
    }

    [Test]
    public void Constructor_rejects_missing_middleware_dependency()
    {
        var exception = Assert.Throws<InvalidOperationException>(() =>
            CreateService(new MissingDependencyMiddleware()));

        Assert.That(exception!.Message, Does.Contain("not registered"));
    }

    [Test]
    public void Constructor_rejects_cyclic_middleware_dependencies()
    {
        var exception = Assert.Throws<InvalidOperationException>(() =>
            CreateService(new CyclicFirstMiddleware(), new CyclicSecondMiddleware()));

        Assert.That(exception!.Message, Does.Contain("cycle"));
    }

    [Test]
    public async Task ExecuteAsync_publishes_pipeline_stopped_event()
    {
        var eventPublisher = new Mock<IInvokableEventPublisher>();
        var job = new Job("job-1", new PipelineTarget(), typeof(PipelineTarget).GetMethod(nameof(PipelineTarget.Run))!);
        var context = new JobExecutionContext(
            new JobTask(job),
            Mock.Of<IServiceProvider>(),
            DateTime.UtcNow);
        var service = new JobExecutionPipelineService(
            new TestLogger<JobExecutionPipelineService>(),
            new IExecutionMiddleware[] { new StopMiddleware("blocked") },
            eventPublisher.Object);

        await service.ExecuteAsync(context, () => Task.CompletedTask);

        eventPublisher.Verify(item => item.PublishAsync(
            It.Is<JobExecutionEvent>(executionEvent =>
                executionEvent.Type == JobExecutionEventType.PipelineStopped &&
                ReferenceEquals(executionEvent.Job, job) &&
                executionEvent.Message == "blocked"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private static JobExecutionPipelineService CreateService(
        params IExecutionMiddleware[] middleware)
    {
        return CreateServiceWithLogger(null, middleware);
    }

    private static JobExecutionPipelineService CreateServiceWithLogger(
        ILogger<JobExecutionPipelineService>? logger,
        params IExecutionMiddleware[] middleware)
    {
        return new JobExecutionPipelineService(
            logger ?? new TestLogger<JobExecutionPipelineService>(),
            middleware);
    }

    private sealed class StopThenNextMiddleware : IExecutionMiddleware
    {
        private readonly string message;

        public StopThenNextMiddleware(string message)
        {
            this.message = message;
        }

        public async Task InvokeAsync(IExecutionPipelineContext context, AsyncExecutionDelegate next)
        {
            context.Stop(message);
            await next();
        }
    }

    private sealed class MultipleNextMiddleware : IExecutionMiddleware
    {
        public async Task InvokeAsync(IExecutionPipelineContext context, AsyncExecutionDelegate next)
        {
            await next();
            await next();
        }
    }

    private sealed class RecordingMiddleware : IExecutionMiddleware
    {
        private readonly string name;
        private readonly ICollection<string> calls;

        public RecordingMiddleware(string name, ICollection<string> calls)
        {
            this.name = name;
            this.calls = calls;
        }

        public async Task InvokeAsync(IExecutionPipelineContext context, AsyncExecutionDelegate next)
        {
            calls.Add($"{name}-before");
            await next();
            calls.Add($"{name}-after");
        }
    }

    private sealed class DependencyMiddleware : IExecutionMiddleware
    {
        private readonly ICollection<string> calls;

        public DependencyMiddleware(ICollection<string> calls)
        {
            this.calls = calls;
        }

        public async Task InvokeAsync(IExecutionPipelineContext context, AsyncExecutionDelegate next)
        {
            calls.Add("dependency-before");
            await next();
            calls.Add("dependency-after");
        }
    }

    [ExecutionMiddlewareAfter(typeof(DependencyMiddleware))]
    private sealed class DependentMiddleware : IExecutionMiddleware
    {
        private readonly ICollection<string> calls;

        public DependentMiddleware(ICollection<string> calls)
        {
            this.calls = calls;
        }

        public async Task InvokeAsync(IExecutionPipelineContext context, AsyncExecutionDelegate next)
        {
            calls.Add("dependent-before");
            await next();
            calls.Add("dependent-after");
        }
    }

    [ExecutionMiddlewareAfter(typeof(RequiredMiddleware))]
    private sealed class MissingDependencyMiddleware : IExecutionMiddleware
    {
        public Task InvokeAsync(IExecutionPipelineContext context, AsyncExecutionDelegate next)
        {
            return Task.CompletedTask;
        }
    }

    private sealed class RequiredMiddleware : IExecutionMiddleware
    {
        public Task InvokeAsync(IExecutionPipelineContext context, AsyncExecutionDelegate next)
        {
            return Task.CompletedTask;
        }
    }

    [ExecutionMiddlewareAfter(typeof(CyclicSecondMiddleware))]
    private sealed class CyclicFirstMiddleware : IExecutionMiddleware
    {
        public Task InvokeAsync(IExecutionPipelineContext context, AsyncExecutionDelegate next)
        {
            return Task.CompletedTask;
        }
    }

    [ExecutionMiddlewareAfter(typeof(CyclicFirstMiddleware))]
    private sealed class CyclicSecondMiddleware : IExecutionMiddleware
    {
        public Task InvokeAsync(IExecutionPipelineContext context, AsyncExecutionDelegate next)
        {
            return Task.CompletedTask;
        }
    }

    private sealed class StopMiddleware : IExecutionMiddleware
    {
        private readonly string message;

        public StopMiddleware(string message)
        {
            this.message = message;
        }

        public Task InvokeAsync(IExecutionPipelineContext context, AsyncExecutionDelegate next)
        {
            context.Stop(message);
            return Task.CompletedTask;
        }
    }

    private sealed class NoNextMiddleware : IExecutionMiddleware
    {
        public Task InvokeAsync(IExecutionPipelineContext context, AsyncExecutionDelegate next)
        {
            return Task.CompletedTask;
        }
    }

    private sealed class TestLogger<T> : ILogger<T>
    {
        public List<string> Entries { get; } = new();

        public IDisposable BeginScope<TState>(TState state) where TState : notnull
        {
            return NullScope.Instance;
        }

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Entries.Add(formatter(state, exception));
        }

        private sealed class NullScope : IDisposable
        {
            public static readonly NullScope Instance = new();

            public void Dispose()
            {
            }
        }
    }

    private sealed class PipelineTarget
    {
        public void Run()
        {
        }
    }
}