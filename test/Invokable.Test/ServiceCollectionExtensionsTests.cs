using Invokable.Factory;
using Invokable.Conditions;
using Invokable.Service;
using Microsoft.Extensions.DependencyInjection;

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
        Assert.That(services.Any(descriptor => descriptor.ServiceType == typeof(IJobService) && descriptor.ImplementationType == typeof(JobService)), Is.True);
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
}