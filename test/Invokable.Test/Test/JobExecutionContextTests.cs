using Moq;

namespace Invokable.Test;

public class JobExecutionContextTests
{
    [Test]
    public void Constructor_initializes_immutable_context_values()
    {
        var jobTask = new Mock<IJobTask>().Object;
        var serviceProvider = new Mock<IServiceProvider>().Object;
        var signalDate = new DateTime(2026, 12, 5, 22, 50, 0, DateTimeKind.Utc);

        var context = new JobExecutionContext(jobTask, serviceProvider, signalDate);

        Assert.That(context.JobTask, Is.SameAs(jobTask));
        Assert.That(context.ServiceProvider, Is.SameAs(serviceProvider));
        Assert.That(context.SignalDate, Is.EqualTo(signalDate));
        Assert.That(context.Logger, Is.EqualTo(Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance));
        Assert.That(context, Is.AssignableTo<IJobExecutionContext>());
    }

    [Test]
    public void Constructor_accepts_a_custom_logger()
    {
        var context = new JobExecutionContext(
            Mock.Of<IJobTask>(),
            Mock.Of<IServiceProvider>(),
            DateTime.UtcNow,
            Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance);

        Assert.That(context.Logger, Is.EqualTo(Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance));
    }

    [Test]
    public void State_is_carried_to_the_job_task()
    {
        var jobTask = new JobTask(new Job("job-1", null, typeof(JobExecutionContextTests).GetMethod(nameof(State_is_carried_to_the_job_task))!));
        var context = new JobExecutionContext(jobTask, Mock.Of<IServiceProvider>(), DateTime.UtcNow);

        context.State = "processing";

        Assert.That(context.State, Is.EqualTo("processing"));
        Assert.That(jobTask.State, Is.EqualTo("processing"));
    }

    [Test]
    public void State_is_null_and_ignored_for_foreign_job_tasks()
    {
        var context = new JobExecutionContext(Mock.Of<IJobTask>(), Mock.Of<IServiceProvider>(), DateTime.UtcNow);

        Assert.That(context.State, Is.Null);
        Assert.DoesNotThrow(() => context.State = "processing");
        Assert.That(context.State, Is.Null);
    }
}