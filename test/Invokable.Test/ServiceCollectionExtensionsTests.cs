using Invokable.Factory;
using Invokable.Conditions;
using Invokable.Configuration;
using Invokable.Service;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Linq.Expressions;

namespace Invokable;

public class ServiceCollectionExtensionsTests
{
    [Test]
    public void AddInvokable_registers_factory_and_job_service()
    {
        var services = new ServiceCollection();

        var result = services.AddInvokable();

        Assert.That(result, Is.SameAs(services));
        Assert.That(services.Any(descriptor => descriptor.ServiceType == typeof(IJobFactory) && descriptor.ImplementationType == typeof(JobFactory)), Is.True);
        Assert.That(services.Any(descriptor => descriptor.ServiceType == typeof(IJobService)), Is.True);
        Assert.That(services.Any(descriptor => descriptor.ServiceType == typeof(IJobTaskService) && descriptor.ImplementationType == typeof(JobTaskService)), Is.True);
        Assert.That(services.Any(descriptor => descriptor.ServiceType == typeof(IJobTaskExecutionService) && descriptor.ImplementationType == typeof(JobTaskExecutionService)), Is.True);
        Assert.That(services.Any(descriptor => descriptor.ServiceType == typeof(IJobTargetObjectCacheService) && descriptor.ImplementationType == typeof(JobTargetObjectCacheService)), Is.True);
        Assert.That(services.Any(descriptor => descriptor.ServiceType == typeof(IJobExecutionConditionService) && descriptor.ImplementationType == typeof(JobExecutionConditionService)), Is.True);
        Assert.That(services.Any(descriptor => descriptor.ServiceType == typeof(IJobExecutionPipelineService) && descriptor.ImplementationType == typeof(JobExecutionPipelineService)), Is.True);
        Assert.That(services.Any(descriptor => descriptor.ServiceType == typeof(IExecutionConditionGroup) && descriptor.ImplementationType == typeof(ExecutionConditionGroup)), Is.True);
        Assert.That(services.Any(descriptor => descriptor.ServiceType == typeof(JobExecutionContext)), Is.False);
    }

    [Test]
    public void AddInvokable_invokes_configuration_callback()
    {
        var services = new ServiceCollection();
        var called = false;

        services.AddInvokable(_ => called = true);

        Assert.That(called, Is.True);
    }

    [Test]
    public void AddInvokable_registers_services_as_singletons()
    {
        var services = new ServiceCollection();
        services.AddInvokable();

        var serviceTypes = new[]
        {
            typeof(IJobFactory),
            typeof(IJobService),
            typeof(IJobTaskService),
            typeof(IJobTaskExecutionService),
            typeof(IJobTargetObjectCacheService),
            typeof(IJobExecutionConditionService),
            typeof(IJobExecutionPipelineService),
            typeof(IExecutionConditionGroup)
        };

        Assert.That(
            services.Where(item => serviceTypes.Contains(item.ServiceType)).All(item => item.Lifetime == ServiceLifetime.Singleton),
            Is.True);
    }

    [Test]
    public async Task AddInvokable_materializes_configured_jobs_into_the_job_service()
    {
        var services = new ServiceCollection();
        services.AddSingleton(typeof(ILogger<>), typeof(TestLogger<>));
        Action action = static () => { };
        Expression<Func<TestTarget, Delegate>> expressionSelector = static target => target.Run;

        services.AddInvokable(builder =>
        {
            builder.ConfigureJobs(jobs =>
            {
                jobs.Add(action, description => description.Id("delegate-job"));
                jobs.Add(expressionSelector, description => description.Id("expression-job"));
            });
        });

        using var provider = services.BuildServiceProvider();
        var jobService = provider.GetRequiredService<IJobService>();

        var delegateJob = jobService.Read("delegate-job");
        Assert.That(delegateJob.TargetMethod, Is.EqualTo(action.Method));

        var expressionJob = jobService.Read("expression-job");
        Assert.That(expressionJob.TargetMethod, Is.EqualTo(typeof(TestTarget).GetMethod(nameof(TestTarget.Run))));

        var jobTask = await jobService.ExecuteAsync(delegateJob);
        await jobTask.Task;

        Assert.That(jobTask.Status.Status, Is.EqualTo(JobTaskStatusEnum.Completed));
    }

    private sealed class TestTarget
    {
        public void Run()
        {
        }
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