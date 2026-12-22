using Invokable.Configuration.Module;
using Invokable.Observability;
using Microsoft.Extensions.DependencyInjection;
using System.Linq;

using Invokable.Configuration;
namespace Invokable.Abstractions.Test.Configuration;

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
    public void AddInvokableModule_applies_the_configuration_callback()
    {
        var services = new ServiceCollection();
        var builder = new InvokableConfigurationBuilder(services);

        builder.AddInvokableModule<TestModule>(module => module.Value = 42);

        var module = (TestModule)services.Single(service => service.ServiceType == typeof(TestModule)).ImplementationInstance!;
        Assert.That(module.Value, Is.EqualTo(42));
        Assert.That(services.Any(service => service.ServiceType == typeof(TestModuleService)), Is.True);
    }

    [Test]
    public void ConfigureJobs_reuses_one_collection_across_calls()
    {
        var services = new ServiceCollection();
        var builder = new InvokableConfigurationBuilder(services);
        Action action = static () => { };

        builder.ConfigureJobs(jobs => jobs.Add(action).Id("job-1"));
        builder.ConfigureJobs(jobs => jobs.Add(action).Id("job-2"));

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

    [Test]
    public void ConfigureJobTaskCache_registers_the_configured_options()
    {
        var services = new ServiceCollection();
        var builder = new InvokableConfigurationBuilder(services);

        var result = builder.ConfigureJobTaskCache(options => options.MaxJobTaskCache = 5);

        Assert.That(result, Is.SameAs(builder));
        var descriptor = services.Single(service => service.ImplementationInstance is JobTaskCacheOptions);
        Assert.That(((JobTaskCacheOptions)descriptor.ImplementationInstance!).MaxJobTaskCache, Is.EqualTo(5));
    }

    [Test]
    public void ConfigureJobTaskCache_defaults_to_unlimited()
    {
        var services = new ServiceCollection();
        var builder = new InvokableConfigurationBuilder(services);

        builder.ConfigureJobTaskCache();

        var descriptor = services.Single(service => service.ImplementationInstance is JobTaskCacheOptions);
        Assert.That(((JobTaskCacheOptions)descriptor.ImplementationInstance!).MaxJobTaskCache, Is.Null);
    }

    [Test]
    public void AddFeature_attaches_the_feature_by_type()
    {
        var services = new ServiceCollection();
        var builder = new InvokableConfigurationBuilder(services);
        var feature = new TestGlobalFeature(7);

        var result = builder.AddFeature(feature);

        Assert.That(result, Is.SameAs(builder));
        Assert.That(builder.Features[typeof(TestGlobalFeature)], Is.SameAs(feature));
    }

    [Test]
    public void Features_is_empty_by_default()
    {
        var builder = new InvokableConfigurationBuilder(new ServiceCollection());

        Assert.That(builder.Features, Is.Empty);
    }

    public sealed record TestGlobalFeature(int Days);

    private sealed record CustomEvent : IInvokableEvent;

    private sealed class TestModule : IInvokableModule
    {
        public string Name => "Test";

        public int Value { get; set; }

        public void ConfigureServices(IServiceCollection services)
        {
            services.AddSingleton(new TestModuleService(Value));
        }

        public void Configure(IInvokableConfigurationBuilder builder)
        {
        }
    }

    private sealed record TestModuleService(int Value);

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