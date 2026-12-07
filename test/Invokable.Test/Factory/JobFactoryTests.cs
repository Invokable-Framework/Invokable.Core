using Invokable.Configuration;
using System.Reflection;

namespace Invokable.Factory;

public class JobFactoryTests
{
    [Test]
    public void CreateJob_returns_a_job_instance()
    {
        var description = new JobDescription("job-1", null, typeof(JobFactoryTests).GetMethod(nameof(CreateJob_returns_a_job_instance))!);
        var factory = new JobFactory();

        var result = factory.CreateJob(description);

        Assert.That(result, Is.Not.Null);
        Assert.That(result, Is.TypeOf<Job>());
    }
}