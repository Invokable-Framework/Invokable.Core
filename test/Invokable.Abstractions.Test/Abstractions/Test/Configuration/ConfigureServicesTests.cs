using Microsoft.Extensions.DependencyInjection;
using System;

using Invokable.Configuration;
namespace Invokable.Abstractions.Test.Configuration;

public class ConfigureServicesTests
{
    [Test]
    public void ConfigureServices_runs_the_callback_against_the_service_collection()
    {
        var services = new ServiceCollection();

        new InvokableConfigurationBuilder(services).ConfigureServices(collection => collection.AddSingleton<TestService>());

        Assert.That(services, Has.Count.EqualTo(1));
        Assert.That(services[0].ServiceType, Is.EqualTo(typeof(TestService)));
    }

    [Test]
    public void ConfigureServices_rejects_a_null_callback()
    {
        var services = new ServiceCollection();

        Assert.That(() => new InvokableConfigurationBuilder(services).ConfigureServices(null!), Throws.ArgumentNullException);
    }

    private sealed class TestService
    {
    }
}
