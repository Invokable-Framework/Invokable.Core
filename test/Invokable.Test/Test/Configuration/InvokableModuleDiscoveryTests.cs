using Invokable.Configuration.Module;
using Microsoft.Extensions.DependencyInjection;
using System.Linq;
using System;

namespace Invokable.Test.Configuration;

public class InvokableModuleDiscoveryTests
{
    [Test]
    public void AddInvokable_discovers_the_module_that_opted_in()
    {
        var services = new ServiceCollection().AddInvokable();

        Assert.That(services.BuildServiceProvider().GetRequiredService<DiscoverableModuleMarker>(), Is.Not.Null);
        Assert.That(ModuleRegistrationsOf(services, typeof(DiscoverableTestModule)), Is.EqualTo(1));
    }

    [Test]
    public void The_explicit_registration_and_the_discovery_apply_the_module_exactly_once()
    {
        var services = new ServiceCollection().AddInvokable(configure => configure.AddInvokableModule<DiscoverableTestModule>());

        Assert.That(services.BuildServiceProvider().GetServices<DiscoverableModuleMarker>().Count(), Is.EqualTo(1));
        Assert.That(ModuleRegistrationsOf(services, typeof(DiscoverableTestModule)), Is.EqualTo(1));
    }

    [Test]
    public void A_second_AddInvokable_on_the_same_services_does_not_apply_the_module_again()
    {
        var services = new ServiceCollection();
        services.AddInvokable();
        services.AddInvokable();

        Assert.That(services.BuildServiceProvider().GetServices<DiscoverableModuleMarker>().Count(), Is.EqualTo(1));
    }

    [Test]
    public void The_module_without_the_opt_in_attribute_is_not_discovered()
    {
        var services = new ServiceCollection().AddInvokable();

        Assert.That(services.BuildServiceProvider().GetService<UndiscoverableModuleMarker>(), Is.Null);
    }

    private static int ModuleRegistrationsOf(IServiceCollection services, Type moduleType)
    {
        return services.Count(descriptor =>
            descriptor.ServiceType == typeof(InvokableModuleRegistration)
            && descriptor.ImplementationInstance is InvokableModuleRegistration registration
            && registration.Module.GetType() == moduleType);
    }
}
