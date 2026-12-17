using Invokable.Exceptions;
using Invokable.Module;

namespace Invokable;

public class ExceptionTypeTests
{
    [Test]
    public void JobParameterResolutionException_contains_resolution_context()
    {
        var method = typeof(Target).GetMethod(nameof(Target.Run))!;

        var exception = new JobParameterResolutionException("dependency", typeof(IDependency), method);

        Assert.That(exception.ParameterName, Is.EqualTo("dependency"));
        Assert.That(exception.ParameterType, Is.EqualTo(typeof(IDependency)));
        Assert.That(exception.TargetMethod, Is.SameAs(method));
        Assert.That(exception.Message, Does.Contain(nameof(Target.Run)));
    }

    [Test]
    public void ConfigurationException_is_an_InvokableException()
    {
        var exception = new InvokableConfigurationException("configuration failed");

        Assert.That(exception, Is.TypeOf<InvokableConfigurationException>());
        Assert.That(exception, Is.AssignableTo<InvokableException>());
    }

    private sealed class Target
    {
        public void Run(IDependency dependency)
        {
        }
    }

    private interface IDependency
    {
    }
}
