using Invokable.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Invokable.Configuration.Module;
namespace Invokable.Test.Configuration.Module;

public class InvokableModuleTests
{
    [Test]
    public void AddInvokableModule_registers_module_and_configures_services()
    {
        var services = new ServiceCollection();

        new InvokableConfigurationBuilder(services).AddInvokableModule<TestModule>();

        var module = services
            .Single(item => item.ServiceType == typeof(TestModule))
            .ImplementationInstance as TestModule
            ?? throw new InvalidOperationException("The test module was not registered as an instance.");
        var manager = CreateManager(services);

        Assert.That(module.ServicesConfigured, Is.True);
        Assert.That(module.ConfigurationConfigured, Is.True);
        Assert.That(manager.Modules, Has.One.SameAs(module));
    }

    [Test]
    public void ModuleManager_rejects_duplicate_module_names()
    {
        var services = new ServiceCollection();
        var builder = new InvokableConfigurationBuilder(services);
        builder.AddInvokableModule<TestModule>();
        builder.AddInvokableModule<DuplicateNameModule>();
        var exception = Assert.Throws<InvokableConfigurationException>(() => CreateManager(services));

        Assert.That(exception!.Message, Does.Contain("already registered"));
    }

    [Test]
    public void ModuleManager_rejects_empty_module_names()
    {
        var services = new ServiceCollection();
        var builder = new InvokableConfigurationBuilder(services);
        builder.AddInvokableModule<EmptyNameModule>();

        var exception = Assert.Throws<InvokableConfigurationException>(() => CreateManager(services));

        Assert.That(exception!.Message, Does.Contain("non-empty name"));
    }

    [Test]
    public void AddInvokableModule_wraps_configuration_errors()
    {
        var services = new ServiceCollection();

        var exception = Assert.Throws<InvokableConfigurationException>(() =>
            new InvokableConfigurationBuilder(services).AddInvokableModule<FailingModule>());

        Assert.That(exception!.InnerException, Is.TypeOf<InvalidOperationException>());
    }

    private static IInvokableModuleManager CreateManager(ServiceCollection services)
    {
        var registrations = services
            .Where(item => item.ServiceType == typeof(InvokableModuleRegistration))
            .Select(item => (InvokableModuleRegistration)item.ImplementationInstance!);

        return new InvokableModuleManager(registrations);
    }

    public sealed class TestModule : IInvokableModule
    {
        public string Name => "Test";

        public bool ServicesConfigured { get; private set; }

        public bool ConfigurationConfigured { get; private set; }

        public void ConfigureServices(IServiceCollection services)
        {
            ServicesConfigured = true;
        }

        public void Configure(IInvokableConfigurationBuilder builder)
        {
            ConfigurationConfigured = true;
        }
    }

    public sealed class DuplicateNameModule : IInvokableModule
    {
        public string Name => "Test";

        public void ConfigureServices(IServiceCollection services)
        {
        }

        public void Configure(IInvokableConfigurationBuilder builder)
        {
        }
    }

    public sealed class EmptyNameModule : IInvokableModule
    {
        public string Name => " ";

        public void ConfigureServices(IServiceCollection services)
        {
        }

        public void Configure(IInvokableConfigurationBuilder builder)
        {
        }
    }

    public sealed class FailingModule : IInvokableModule
    {
        public string Name => "Failing";

        public void ConfigureServices(IServiceCollection services)
        {
            throw new InvalidOperationException("module configuration failed");
        }

        public void Configure(IInvokableConfigurationBuilder builder)
        {
        }
    }
}