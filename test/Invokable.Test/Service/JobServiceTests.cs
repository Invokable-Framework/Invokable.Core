using Invokable.Configuration;
using Invokable.Factory;
using Microsoft.Extensions.Logging;
using Moq;
using System.Linq.Expressions;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Service;

public class JobServiceTests
{
    [Test]
    public void Add_creates_and_returns_job_and_applies_configuration()
    {
        var expectedJob = new Mock<IJob>().Object;
        var target = new TestTarget();
        Delegate targetDelegate = target.Run;

        var factory = new Mock<IJobFactory>();
        factory.Setup(item => item.CreateJob(It.IsAny<JobDescription>())).Returns(expectedJob);

        var service = CreateService(factory);

        var result = service.Add(targetDelegate, builder => builder.Id("job-1"));

        Assert.That(result, Is.SameAs(expectedJob));
        factory.Verify(item => item.CreateJob(It.Is<JobDescription>(description =>
            description.Id == "job-1" &&
            ReferenceEquals(description.TargetObject, target) &&
            description.TargetMethod == typeof(TestTarget).GetMethod(nameof(TestTarget.Run)))), Times.Once);
    }

    [Test]
    public void Add_rejects_duplicate_ids()
    {
        var method = typeof(JobServiceTests).GetMethod(nameof(Add_rejects_duplicate_ids))!;
        var description = new JobDescription("job-1", null, method);
        new JobDescriptionBuilder(description).Id("duplicate");

        var factory = new Mock<IJobFactory>();
        factory.Setup(item => item.CreateJob(It.IsAny<JobDescription>())).Returns(new Mock<IJob>().Object);

        var service = CreateService(factory);

        service.Add(description);

        var exception = Assert.Throws<InvalidOperationException>(() => service.Add(description));

        Assert.That(exception!.Message, Does.Contain("duplicate"));
        factory.Verify(item => item.CreateJob(It.IsAny<JobDescription>()), Times.Once);
    }

    [Test]
    public void Add_expression_overload_resolves_target_method()
    {
        Expression<Func<TestTarget, Delegate>> targetExpression = target => target.Run;

        var factory = new Mock<IJobFactory>();
        factory.Setup(item => item.CreateJob(It.IsAny<JobDescription>())).Returns(new Mock<IJob>().Object);

        var service = CreateService(factory);

        service.Add(targetExpression);

        factory.Verify(item => item.CreateJob(It.Is<JobDescription>(description =>
            description.TargetMethod == typeof(TestTarget).GetMethod(nameof(TestTarget.Run)))), Times.Once);
    }

    [Test]
    public void Execute_delegates_to_job_task_service()
    {
        var job = Mock.Of<IJob>();
        var expectedTask = Mock.Of<IJobTask>();

        var taskService = new Mock<IJobTaskService>();
        taskService.Setup(item => item.Execute(job)).Returns(expectedTask);

        var service = new JobService(
            Mock.Of<ILogger<JobService>>(),
            new Mock<IJobFactory>().Object,
            taskService.Object);

        var result = service.Execute(job);

        Assert.That(result, Is.SameAs(expectedTask));
        taskService.Verify(item => item.Execute(job), Times.Once);
    }

    [Test]
    public async Task ExecuteAsync_delegates_to_job_task_service()
    {
        var job = Mock.Of<IJob>();
        var expectedTask = Mock.Of<IJobTask>();

        var taskService = new Mock<IJobTaskService>();
        taskService
            .Setup(item => item.ExecuteAsync(job, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedTask);

        var service = new JobService(
            Mock.Of<ILogger<JobService>>(),
            new Mock<IJobFactory>().Object,
            taskService.Object);

        var result = await service.ExecuteAsync(job);

        Assert.That(result, Is.SameAs(expectedTask));
        taskService.Verify(item => item.ExecuteAsync(job, It.IsAny<CancellationToken>()), Times.Once);
    }

    private static JobService CreateService(Mock<IJobFactory> factory)
    {
        return new JobService(Mock.Of<ILogger<JobService>>(), factory.Object, Mock.Of<IJobTaskService>());
    }

    private sealed class TestTarget
    {
        public void Run()
        {
        }
    }
}