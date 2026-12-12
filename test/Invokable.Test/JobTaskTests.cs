namespace Invokable;

public class JobTaskTests
{
    [Test]
    public void Constructor_stores_job_and_starts_pending()
    {
        var job = new Job("job-1", null, typeof(JobTaskTests).GetMethod(nameof(Constructor_stores_job_and_starts_pending))!);

        var task = new JobTask(job);

        Assert.That(task.Job, Is.SameAs(job));
        Assert.That(task.Status, Is.EqualTo(JobTaskStatus.Pending));
    }
}