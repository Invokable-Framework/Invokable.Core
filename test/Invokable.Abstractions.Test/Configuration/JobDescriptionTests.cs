using Invokable.Configuration;
using System.Reflection;

namespace Invokable.Tests.Configuration;

public class JobDescriptionTests
{
    [Test]
    public void Constructor_stores_target_and_method_and_generates_id()
    {
        var target = new object();
        var method = typeof(JobDescriptionTests).GetMethod(nameof(Constructor_stores_target_and_method_and_generates_id), BindingFlags.Instance | BindingFlags.Public)!;

        var description = new JobDescription(target, method);

        Assert.That(description.TargetObject, Is.SameAs(target));
        Assert.That(description.TargetMethod, Is.EqualTo(method));
        Assert.That(description.Id, Is.Not.Null.And.Not.Empty);
    }
}