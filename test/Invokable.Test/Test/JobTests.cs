namespace Invokable.Test;

public class JobTests
{
    [Test]
    public void Job_implements_IJob()
    {
        var job = new Job("job-1", null, typeof(JobTests).GetMethod(nameof(Job_implements_IJob))!);

        Assert.That(job, Is.AssignableTo<IJob>());
    }

    [Test]
    public void Constructor_stores_values_and_uses_id_as_default_name()
    {
        var target = new object();
        var method = typeof(JobTests).GetMethod(nameof(Constructor_stores_values_and_uses_id_as_default_name))!;

        var job = new Job("job-1", target, method);

        Assert.That(job.Id, Is.EqualTo("job-1"));
        Assert.That(job.TargetObject, Is.SameAs(target));
        Assert.That(job.TargetMethod, Is.EqualTo(method));
        Assert.That(job.Name, Is.EqualTo("job-1"));
    }
}