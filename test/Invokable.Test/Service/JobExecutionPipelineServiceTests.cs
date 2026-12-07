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
    public void Execute_warns_when_middleware_does_not_call_next()
    {
        var logger = new TestLogger<JobExecutionPipelineService>();
        var service = CreateServiceWithLogger(logger, new NoNextMiddleware());

        service.Execute(Mock.Of<IJobExecutionContext>(), () => { });

        Assert.That(logger.Entries, Has.Some.Matches<string>(entry =>
            entry.Contains("did not call next", StringComparison.Ordinal)));
    }

    [Test]
    public void Execute_does_not_warn_when_middleware_stops_pipeline()
    {
        var logger = new TestLogger<JobExecutionPipelineService>();
        var service = CreateServiceWithLogger(logger, new StopMiddleware("blocked"));

        service.Execute(Mock.Of<IJobExecutionContext>(), () => { });

        Assert.That(logger.Entries, Has.None.Matches<string>(entry =>
            entry.Contains("did not call next", StringComparison.Ordinal)));
        Assert.That(logger.Entries, Has.Some.Matches<string>(entry =>
            entry.Contains("stopped the pipeline", StringComparison.Ordinal)));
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
            middleware,
            logger ?? Mock.Of<ILogger<JobExecutionPipelineService>>());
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