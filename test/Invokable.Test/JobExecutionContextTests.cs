using Moq;

namespace Invokable.Tests;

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
        Assert.That(context, Is.AssignableTo<IJobExecutionContext>());
    }
}