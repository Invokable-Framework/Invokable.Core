using Invokable.Configuration;
using System.Reflection;

namespace Invokable.Factory;

public class JobFactoryTests
{
    [Test]
    public void CreateJob_maps_description_to_job()
    {
        var target = new object();
        var method = typeof(JobFactoryTests).GetMethod(nameof(CreateJob_maps_description_to_job))!;
        var description = new JobDescription("job-1", target, method);
        var factory = new JobFactory();

        var result = factory.CreateJob(description);

        Assert.That(result, Is.TypeOf<Job>());
        Assert.That(result.Id, Is.EqualTo("job-1"));
        Assert.That(result.TargetObject, Is.SameAs(target));
        Assert.That(result.TargetMethod, Is.EqualTo(method));
        Assert.That(result.Name, Is.EqualTo("job-1"));
    }
}