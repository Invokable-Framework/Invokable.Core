using Invokable.Configuration;
using Invokable.Factory;
using Invokable.Pipeline;
using Invokable.Service;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Invokable.Test.Integration;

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

    [Test]
    public async Task Feature_handle_receives_the_job_feature_in_the_target_method()
    {
        var services = new ServiceCollection();
        services.AddSingleton(typeof(ILogger<>), typeof(TestLogger<>));
        services.AddSingleton<RetryRegistry>();

        services.AddInvokable(builder =>
        {
            builder.ConfigureJobs(jobs =>
            {
                jobs.Add<RetryingWorker>(worker => worker.RunAsync)
                    .Id("handle-report")
                    .Retry(3);
            });
        });

        using var provider = services.BuildServiceProvider();
        var registry = provider.GetRequiredService<RetryRegistry>();
        var jobService = provider.GetRequiredService<IJobService>();

        var jobTask = await jobService.ExecuteAsync(jobService.Read("handle-report"));
        await jobTask.Task;

        Assert.That(jobTask.Status.Status, Is.EqualTo(JobTaskStatusEnum.Completed));
        Assert.That(registry.ObservedFeatureAttempts, Is.EqualTo(3));
    }

    [Test]
    public async Task Constructor_injection_receives_the_global_feature()
    {
        var services = new ServiceCollection();
        services.AddSingleton(typeof(ILogger<>), typeof(TestLogger<>));
        services.AddSingleton<RetryRegistry>();

        services.AddInvokable(builder =>
        {
            builder.AddFeature(new RetryOptions(9));
            builder.ConfigureJobs(jobs =>
            {
                jobs.Add<GlobalWorker>(worker => worker.RunAsync).Id("global-report");
            });
        });

        using var provider = services.BuildServiceProvider();
        var registry = provider.GetRequiredService<RetryRegistry>();
        var jobService = provider.GetRequiredService<IJobService>();

        var jobTask = await jobService.ExecuteAsync(jobService.Read("global-report"));
        await jobTask.Task;

        Assert.That(jobTask.Status.Status, Is.EqualTo(JobTaskStatusEnum.Completed));
        Assert.That(registry.ObservedGlobalAttempts, Is.EqualTo(9));
    }

    [Test]
    public void AddInvokable_registers_the_globals_dictionary_for_constructor_injection()
    {
        var services = new ServiceCollection();
        services.AddInvokable(builder => builder.AddFeature(new RetryOptions(9)));
        using var provider = services.BuildServiceProvider();

        var dict = provider.GetService<IReadOnlyDictionary<object, object?>>();
        Assert.That(dict, Is.Not.Null, "1: the globals dictionary is registered in DI");
        Assert.That(dict!.ContainsKey(typeof(RetryOptions)), Is.True, "2: the feature is attached to the live dictionary");

        var cache = provider.GetRequiredService<IJobTargetObjectCacheService>();
        var method = typeof(ProbeTarget).GetMethod(nameof(ProbeTarget.Run))!;
        var job = new Job("probe", null, method, TargetObjectLifetime.Scoped);
        var target = (ProbeTarget)cache.GetTargetObject(job, provider)!;

        Assert.That(target.Retry.Feature, Is.Not.Null, "3: the constructor-injected handle carries the global value");
    }

    private sealed class ProbeTarget
    {
        public ProbeTarget(IFeature<RetryOptions> retry)
        {
            Retry = retry;
        }

        public IFeature<RetryOptions> Retry { get; }

        public void Run()
        {
        }
    }

    private sealed class Worker
    {
        public Task RunAsync() => Task.CompletedTask;
    }

    private sealed class GlobalWorker
    {
        public GlobalWorker(IFeature<RetryOptions> retry, RetryRegistry registry)
        {
            Retry = retry;
            this.registry = registry;
        }

        private readonly RetryRegistry registry;

        private IFeature<RetryOptions> Retry { get; }

        public Task RunAsync()
        {
            registry.ObserveGlobal(Retry.Feature?.MaxAttempts ?? 0);
            return Task.CompletedTask;
        }
    }

    private sealed class RetryingWorker(RetryRegistry registry)
    {
        public Task RunAsync(IFeature<RetryOptions> retry)
        {
            registry.ObserveFeature(retry.Feature?.MaxAttempts ?? 0);
            return Task.CompletedTask;
        }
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

        public void ObserveFeature(int attempts) => ObservedFeatureAttempts = attempts;

        public int ObservedFeatureAttempts { get; private set; } = -1;

        public void ObserveGlobal(int attempts) => ObservedGlobalAttempts = attempts;

        public int ObservedGlobalAttempts { get; private set; } = -1;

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
