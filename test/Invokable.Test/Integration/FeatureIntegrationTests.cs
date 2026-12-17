using Invokable.Configuration;
using Invokable.Factory;
using Invokable.Pipeline;
using Invokable.Service;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Invokable.Integration;

public class FeatureIntegrationTests
{
    [Test]
    public async Task Feature_factory_transfers_configuration_into_extension_services()
    {
        var services = new ServiceCollection();
        services.AddSingleton(typeof(ILogger<>), typeof(TestLogger<>));
        services.AddSingleton<RetryRegistry>();

        services.AddInvokable(builder =>
        {
            builder.AddJobFeatureFactory<RetryFeatureFactory>();
            builder.AddExecutionMiddleware<RetryMiddleware>();
            builder.ConfigureJobs(jobs =>
            {
                jobs.Add<Worker>(worker => worker.RunAsync)
                    .Id("report")
                    .Retry(3);
            });
        });

        using var provider = services.BuildServiceProvider();
        var jobService = provider.GetRequiredService<IJobService>();
        var registry = provider.GetRequiredService<RetryRegistry>();

        var jobTask = await jobService.ExecuteAsync(jobService.Read("report"));
        await jobTask.Task;

        Assert.That(jobTask.Status.Status, Is.EqualTo(JobTaskStatusEnum.Completed));
        Assert.That(registry.AppliedAttempts("report"), Is.EqualTo(3));
        Assert.That(registry.ObservedByMiddleware("report"), Is.True);
    }

    private sealed class Worker
    {
        public Task RunAsync() => Task.CompletedTask;
    }

    public sealed class RetryFeatureFactory : JobFeatureFactory<RetryOptions>
    {
        private readonly RetryRegistry registry;

        public RetryFeatureFactory(RetryRegistry registry)
        {
            this.registry = registry;
        }

        public override void ApplyFeature(JobDescription jobDescription, IJob job)
        {
            jobDescription.GetFeature<RetryOptions>(out var options);
            registry.Register(job.Id, options ?? new RetryOptions(1));
        }
    }

    public sealed class RetryMiddleware : IExecutionMiddleware
    {
        private readonly RetryRegistry registry;

        public RetryMiddleware(RetryRegistry registry)
        {
            this.registry = registry;
        }

        public Task InvokeAsync(IExecutionPipelineContext context, AsyncExecutionDelegate next)
        {
            registry.MarkObserved(context.ExecutionContext.JobTask.Job.Id);
            return next();
        }
    }

    public sealed class RetryRegistry
    {
        private readonly Dictionary<string, RetryOptions> options = new();
        private readonly HashSet<string> observed = new(StringComparer.Ordinal);

        public void Register(string jobId, RetryOptions retryOptions) => options[jobId] = retryOptions;

        public void MarkObserved(string jobId) => observed.Add(jobId);

        public int AppliedAttempts(string jobId) => options.TryGetValue(jobId, out var value) ? value.MaxAttempts : 0;

        public bool ObservedByMiddleware(string jobId) => observed.Contains(jobId);
    }

    private sealed class TestLogger<T> : ILogger<T>
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => false;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
        }
    }
}

public sealed record RetryOptions(int MaxAttempts);

public static class RetryBuilderExtensions
{
    public static IJobDescriptionBuilder Retry(this IJobDescriptionBuilder builder, int maxAttempts)
    {
        return builder.AddFeature(new RetryOptions(maxAttempts));
    }
}
