using Invokable.Configuration;
using Invokable.Factory;
using System.Reflection;

namespace Invokable.Tests.Factory;

public class JobFactoryTests
{
    [Test]
    public void CreateJob_returns_a_job_instance()
    {
        var description = new JobDescription(null, typeof(JobFactoryTests).GetMethod(nameof(CreateJob_returns_a_job_instance))!);
        var factory = new JobFactory();

        var result = factory.CreateJob(description);

        Assert.That(result, Is.Not.Null);
        Assert.That(result, Is.TypeOf<Job>());
    }
}