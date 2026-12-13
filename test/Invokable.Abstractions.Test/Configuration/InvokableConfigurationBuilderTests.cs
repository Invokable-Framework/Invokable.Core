using Invokable.Observability;
using Microsoft.Extensions.DependencyInjection;
using System.Linq;

namespace Invokable.Configuration;

public class InvokableConfigurationBuilderTests
{
    [Test]
    public void ConfigureJobs_registers_the_collection_and_returns_builder()
    {
        var services = new ServiceCollection();
        var builder = new InvokableConfigurationBuilder(services);

        var result = builder.ConfigureJobs(jobs =>
        {
            jobs.Add(new JobDescription(
                "job-1",
                null,
                typeof(InvokableConfigurationBuilderTests).GetMethod(nameof(ConfigureJobs_registers_the_collection_and_returns_builder))!));
        });

        Assert.That(result, Is.SameAs(builder));
        Assert.That(services.Any(service => service.ServiceType == typeof(JobDescriptionCollection)), Is.True);

        var collection = (JobDescriptionCollection)services.Single(service => service.ServiceType == typeof(JobDescriptionCollection)).ImplementationInstance!;
        Assert.That(collection.Find("job-1"), Is.Not.Null);
    }

    [Test]
    public void ConfigureJobs_reuses_one_collection_across_calls()
    {
        var services = new ServiceCollection();
        var builder = new InvokableConfigurationBuilder(services);
        Action action = static () => { };

        builder.ConfigureJobs(jobs => jobs.Add(action, description => description.Id("job-1")));
        builder.ConfigureJobs(jobs => jobs.Add(action, description => description.Id("job-2")));

        var collection = (JobDescriptionCollection)services.Single(service => service.ServiceType == typeof(JobDescriptionCollection)).ImplementationInstance!;

        Assert.That(collection.ReadAll(), Has.Count.EqualTo(2));
        Assert.That(collection.Find("job-1"), Is.Not.Null);
        Assert.That(collection.Find("job-2"), Is.Not.Null);
    }

    [Test]
    public void ConfigureJobs_throws_argument_null_exception_for_null_configure()
    {
        var services = new ServiceCollection();
        var builder = new InvokableConfigurationBuilder(services);

        Assert.Throws<ArgumentNullException>(() => builder.ConfigureJobs(null!));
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