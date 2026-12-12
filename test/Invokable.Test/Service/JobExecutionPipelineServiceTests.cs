using Invokable.Pipeline;
using Microsoft.Extensions.Logging;
using Moq;

namespace Invokable.Service;

public class JobExecutionPipelineServiceTests
{
    [Test]
    public void Execute_invokes_middleware_and_terminal_in_order()
    {
        var calls = new List<string>();
        var middleware = new IExecutionMiddleware[]
        {
            new RecordingMiddleware("first", calls),
            new RecordingMiddleware("second", calls)
        };
        var service = CreateService(middleware);

        service.Execute(
            Mock.Of<IJobExecutionContext>(),
            () => calls.Add("terminal"));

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
    public void Execute_does_not_invoke_terminal_when_middleware_stops_pipeline()
    {
        var terminalCalled = false;
        var service = CreateService(new StopMiddleware("blocked"));

        service.Execute(
            Mock.Of<IJobExecutionContext>(),
            () => terminalCalled = true);

        Assert.That(terminalCalled, Is.False);
    }

    [Test]
    public void Execute_rejects_middleware_that_does_not_call_next()
    {
        var service = CreateService(new NoNextMiddleware());

        var exception = Assert.Throws<InvalidOperationException>(() =>
            service.Execute(Mock.Of<IJobExecutionContext>(), () => { }));

        Assert.That(exception!.Message, Does.Contain("did not call next"));
    }

    [Test]
    public void Execute_does_not_warn_when_middleware_stops_pipeline()
    {
        var logger = new TestLogger<JobExecutionPipelineService>();
        var service = CreateServiceWithLogger(logger, new StopMiddleware("blocked"));

        service.Execute(Mock.Of<IJobExecutionContext>(), () => { });

        Assert.That(logger.Entries, Has.None.Matches<string>(entry =>
            entry!.Contains("did not call next", StringComparison.Ordinal)));
        Assert.That(logger.Entries, Has.Some.Matches<string>(entry =>
            entry!.Contains("stopped the pipeline", StringComparison.Ordinal)));
    }

    [Test]
    public void Execute_does_not_continue_after_middleware_stops_pipeline()
    {
        var terminalCalled = false;
        var service = CreateService(new StopThenNextMiddleware("blocked"));

        service.Execute(
            Mock.Of<IJobExecutionContext>(),
            () => terminalCalled = true);

        Assert.That(terminalCalled, Is.False);
    }

    [Test]
    public void Execute_rejects_middleware_that_calls_next_more_than_once()
    {
        var service = CreateService(new MultipleNextMiddleware());

        var exception = Assert.Throws<InvalidOperationException>(() =>
            service.Execute(Mock.Of<IJobExecutionContext>(), () => { }));

        Assert.That(exception!.Message, Does.Contain("more than once"));
    }

    [Test]
    public void Execute_orders_middleware_by_after_dependencies()
    {
        var calls = new List<string>();
        var service = CreateService(
            new DependentMiddleware(calls),
            new RecordingMiddleware("unmarked", calls),
            new DependencyMiddleware(calls));

        service.Execute(Mock.Of<IJobExecutionContext>(), () => calls.Add("terminal"));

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

        public void Invoke(IExecutionPipelineContext context, ExecutionDelegate next)
        {
            context.Stop(message);
            next();
        }
    }

    private sealed class MultipleNextMiddleware : IExecutionMiddleware
    {
        public void Invoke(IExecutionPipelineContext context, ExecutionDelegate next)
        {
            next();
            next();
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

        public void Invoke(IExecutionPipelineContext context, ExecutionDelegate next)
        {
            calls.Add($"{name}-before");
            next();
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

        public void Invoke(IExecutionPipelineContext context, ExecutionDelegate next)
        {
            calls.Add("dependency-before");
            next();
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

        public void Invoke(IExecutionPipelineContext context, ExecutionDelegate next)
        {
            calls.Add("dependent-before");
            next();
            calls.Add("dependent-after");
        }
    }

    [ExecutionMiddlewareAfter(typeof(RequiredMiddleware))]
    private sealed class MissingDependencyMiddleware : IExecutionMiddleware
    {
        public void Invoke(IExecutionPipelineContext context, ExecutionDelegate next)
        {
        }
    }

    private sealed class RequiredMiddleware : IExecutionMiddleware
    {
        public void Invoke(IExecutionPipelineContext context, ExecutionDelegate next)
        {
        }
    }

    [ExecutionMiddlewareAfter(typeof(CyclicSecondMiddleware))]
    private sealed class CyclicFirstMiddleware : IExecutionMiddleware
    {
        public void Invoke(IExecutionPipelineContext context, ExecutionDelegate next)
        {
        }
    }

    [ExecutionMiddlewareAfter(typeof(CyclicFirstMiddleware))]
    private sealed class CyclicSecondMiddleware : IExecutionMiddleware
    {
        public void Invoke(IExecutionPipelineContext context, ExecutionDelegate next)
        {
        }
    }

    private sealed class StopMiddleware : IExecutionMiddleware
    {
        private readonly string message;

        public StopMiddleware(string message)
        {
            this.message = message;
        }

        public void Invoke(IExecutionPipelineContext context, ExecutionDelegate next)
        {
            context.Stop(message);
        }
    }

    private sealed class NoNextMiddleware : IExecutionMiddleware
    {
        public void Invoke(IExecutionPipelineContext context, ExecutionDelegate next)
        {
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
}