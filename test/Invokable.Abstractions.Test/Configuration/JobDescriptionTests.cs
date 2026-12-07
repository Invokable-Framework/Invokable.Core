using System.Reflection;

namespace Invokable.Configuration;

public class JobDescriptionTests
{
    [Test]
    public void Constructor_stores_id_target_and_method()
    {
        var target = new object();
        var method = typeof(JobDescriptionTests).GetMethod(nameof(Constructor_stores_id_target_and_method), BindingFlags.Instance | BindingFlags.Public)!;

        var description = new JobDescription("job-1", target, method);

        Assert.That(description.TargetObject, Is.SameAs(target));
        Assert.That(description.TargetMethod, Is.EqualTo(method));
        Assert.That(description.Id, Is.EqualTo("job-1"));
    }
}