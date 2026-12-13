using Invokable.Exceptions;
using Microsoft.Extensions.Logging;
using Moq;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Service;

public class JobTaskServiceTests
{
    [Test]
    public void Execute_delegates_to_execution_service()
    {
        var job = Mock.Of<IJob>();
        var expectedTask = Mock.Of<IJobTask>();

        var executionService = new Mock<IJobTaskExecutionService>();
        executionService.Setup(item => item.Execute(job)).Returns(expectedTask);

        var service = new JobTaskService(Mock.Of<ILogger<JobTaskService>>(), executionService.Object);

        var result = service.Execute(job);

        Assert.That(result, Is.SameAs(expectedTask));
        executionService.Verify(item => item.Execute(job), Times.Once);
    }

    [Test]
    public void Execute_stores_completed_job_task()
    {
        var job = Mock.Of<IJob>();
        var expectedTask = Mock.Of<IJobTask>();

        var executionService = new Mock<IJobTaskExecutionService>();
        executionService.Setup(item => item.Execute(job)).Returns(expectedTask);

        var service = new JobTaskService(Mock.Of<ILogger<JobTaskService>>(), executionService.Object);

        var result = service.Execute(job);

        Assert.That(result, Is.SameAs(expectedTask));
        Assert.That(service.ReadTasks(job), Is.EquivalentTo(new[] { expectedTask }));
        Assert.That(service.ReadAllTasks(), Is.EquivalentTo(new[] { expectedTask }));
    }

    [Test]
    public async Task ExecuteAsync_stores_completed_job_task()
    {
        var job = Mock.Of<IJob>();
        var expectedTask = Mock.Of<IJobTask>();

        var executionService = new Mock<IJobTaskExecutionService>();
        executionService
            .Setup(item => item.ExecuteAsync(job, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedTask);

        var service = new JobTaskService(Mock.Of<ILogger<JobTaskService>>(), executionService.Object);

        var result = await service.ExecuteAsync(job);

        Assert.That(result, Is.SameAs(expectedTask));
        Assert.That(service.ReadTasks(job), Is.EquivalentTo(new[] { expectedTask }));
        Assert.That(service.ReadAllTasks(), Is.EquivalentTo(new[] { expectedTask }));
    }

    [Test]
    public void ReadTasks_separates_tasks_by_job()
    {
        var job1 = Mock.Of<IJob>();
        var job2 = Mock.Of<IJob>();
        var task1 = Mock.Of<IJobTask>();
        var task2 = Mock.Of<IJobTask>();

        var executionService = new Mock<IJobTaskExecutionService>();
        executionService.Setup(item => item.Execute(job1)).Returns(task1);
        executionService.Setup(item => item.Execute(job2)).Returns(task2);

        var service = new JobTaskService(Mock.Of<ILogger<JobTaskService>>(), executionService.Object);
        service.Execute(job1);
        service.Execute(job2);

        Assert.That(service.ReadTasks(job1), Is.EquivalentTo(new[] { task1 }));
        Assert.That(service.ReadTasks(job2), Is.EquivalentTo(new[] { task2 }));
    }

    [Test]
    public void ReadTasks_returns_empty_collection_for_job_without_tasks()
    {
        var service = CreateService();

        Assert.That(service.ReadTasks(Mock.Of<IJob>()), Is.Empty);
    }

    [Test]
    public void ReadTasks_throws_argument_exception_for_null_job()
    {
        var service = CreateService();

        Assert.Throws<ArgumentNullException>(() => service.ReadTasks(null!));
    }

    [Test]
    public void ReadTask_returns_recorded_task_by_id()
    {
        var job = Mock.Of<IJob>();
        var jobTaskId = Guid.NewGuid();
        var expectedTask = new Mock<IJobTask>();
        expectedTask.Setup(item => item.JobTaskId).Returns(jobTaskId);

        var executionService = new Mock<IJobTaskExecutionService>();
        executionService.Setup(item => item.Execute(job)).Returns(expectedTask.Object);

        var service = new JobTaskService(Mock.Of<ILogger<JobTaskService>>(), executionService.Object);
        service.Execute(job);

        var result = service.ReadTask(jobTaskId);

        Assert.That(result, Is.SameAs(expectedTask.Object));
    }

    [Test]
    public void ReadTask_throws_job_task_not_found_exception_for_unknown_id()
    {
        var service = CreateService();

        var exception = Assert.Throws<JobTaskNotFoundException>(() => service.ReadTask(Guid.NewGuid()));

        Assert.That(exception!.Message, Is.Not.Empty);
    }

    [Test]
    public void FindTask_returns_recorded_task_by_id()
    {
        var job = Mock.Of<IJob>();
        var jobTaskId = Guid.NewGuid();
        var expectedTask = new Mock<IJobTask>();
        expectedTask.Setup(item => item.JobTaskId).Returns(jobTaskId);

        var executionService = new Mock<IJobTaskExecutionService>();
        executionService.Setup(item => item.Execute(job)).Returns(expectedTask.Object);

        var service = new JobTaskService(Mock.Of<ILogger<JobTaskService>>(), executionService.Object);
        service.Execute(job);

        var result = service.FindTask(jobTaskId);

        Assert.That(result, Is.SameAs(expectedTask.Object));
    }

    [Test]
    public void FindTask_returns_null_for_unknown_id()
    {
        var service = CreateService();

        Assert.That(service.FindTask(Guid.NewGuid()), Is.Null);
    }

    [Test]
    public void FindTask_finds_task_across_multiple_jobs()
    {
        var job1 = Mock.Of<IJob>();
        var job2 = Mock.Of<IJob>();
        var jobTaskId = Guid.NewGuid();
        var task1 = Mock.Of<IJobTask>();
        var expectedTask = new Mock<IJobTask>();
        expectedTask.Setup(item => item.JobTaskId).Returns(jobTaskId);

        var executionService = new Mock<IJobTaskExecutionService>();
        executionService.Setup(item => item.Execute(job1)).Returns(task1);
        executionService.Setup(item => item.Execute(job2)).Returns(expectedTask.Object);

        var service = new JobTaskService(Mock.Of<ILogger<JobTaskService>>(), executionService.Object);
        service.Execute(job1);
        service.Execute(job2);

        var result = service.FindTask(jobTaskId);

        Assert.That(result, Is.SameAs(expectedTask.Object));
    }

    private static JobTaskService CreateService()
    {
        return new JobTaskService(Mock.Of<ILogger<JobTaskService>>(), new Mock<IJobTaskExecutionService>().Object);
    }
}
