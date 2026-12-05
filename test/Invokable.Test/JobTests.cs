namespace Invokable.Tests;

public class JobTests
{
    [Test]
    public void Job_implements_IJob()
    {
        var job = new Job("job-1", null, typeof(JobTests).GetMethod(nameof(Job_implements_IJob))!);

        Assert.That(job, Is.AssignableTo<IJob>());
    }
}