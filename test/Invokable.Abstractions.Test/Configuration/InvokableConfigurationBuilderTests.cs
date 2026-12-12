using Invokable.Observability;
using Invokable.Service;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;
using System.Linq.Expressions;

namespace Invokable.Configuration;

public class InvokableConfigurationBuilderTests
{
    [Test]
    public void AddJob_registers_configuration_for_job_service_and_returns_builder()
    {
        var services = new ServiceCollection();
        var builder = new InvokableConfigurationBuilder(services);
        var description = new JobDescription("job-1", null, typeof(InvokableConfigurationBuilderTests).GetMethod(nameof(AddJob_registers_configuration_for_job_service_and_returns_builder))!);

        var result = builder.AddJob(description);

        Assert.That(result, Is.SameAs(builder));
        Assert.That(services.Any(service => service.ServiceType == typeof(IConfigureOptions<IJobService>)), Is.True);
    }

    [Test]
    public void AddJob_delegate_overloads_register_configuration()
    {
        var services = new ServiceCollection();
        var builder = new InvokableConfigurationBuilder(services);
        Action action = static () => { };

        builder.AddJob(action);
        Func<TestTarget, Delegate> targetDelegate = static target => (Delegate)target.Run;
        Expression<Func<TestTarget, Delegate>> targetExpression = static target => target.Run;
        builder.AddJob(targetDelegate);
        builder.AddJob(targetExpression);

        Assert.That(services.Count(service => service.ServiceType == typeof(IConfigureOptions<IJobService>)), Is.EqualTo(3));
    }

    [Test]
    public void AddEventHandler_registers_typed_handler()
    {
        var services = new ServiceCollection();
        var builder = new InvokableConfigurationBuilder(services);

        var result = builder.AddEventHandler<CustomEvent, CustomEventHandler>();

        Assert.That(result, Is.SameAs(builder));
        Assert.That(services.Any(service =>
            service.ServiceType == typeof(IInvokableEventHandler<CustomEvent>) &&
            service.ImplementationType == typeof(CustomEventHandler) &&
            service.Lifetime == ServiceLifetime.Singleton), Is.True);
    }

    private sealed record CustomEvent : IInvokableEvent;

    private sealed class CustomEventHandler : IInvokableEventHandler<CustomEvent>
    {
        public Task HandleAsync(CustomEvent @event, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class TestTarget
    {
        public void Run()
        {
        }
    }
}