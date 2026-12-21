using Invokable.Configuration;
using Invokable.Exceptions;
using Invokable.Factory;
using Microsoft.Extensions.Logging;using Invokable.Factory;
using Invokable.Storages;
using Invokable.Storages.Records;
using Microsoft.Extensions.Logging;
using Moq;
using System;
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
        taskService.Setup(item => item.Execute(job, It.IsAny<IReadOnlyDictionary<string, object?>>())).Returns(expectedTask);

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
            .Setup(item => item.ExecuteAsync(job, It.IsAny<CancellationToken>(), It.IsAny<IReadOnlyDictionary<string, object?>>()))
            .ReturnsAsync(expectedTask);

        var service = new JobService(
            Mock.Of<ILogger<JobService>>(),
            new Mock<IJobFactory>().Object,
            taskService.Object);

        var result = await service.ExecuteAsync(job);

        Assert.That(result, Is.SameAs(expectedTask));
        taskService.Verify(item => item.ExecuteAsync(job, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void Read_returns_registered_job()
    {
        var expectedJob = new Mock<IJob>().Object;
        var factory = new Mock<IJobFactory>();
        factory.Setup(item => item.CreateJob(It.IsAny<JobDescription>())).Returns(expectedJob);

        var service = CreateService(factory);
        service.Add(new JobDescription("job-1", null, typeof(TestTarget).GetMethod(nameof(TestTarget.Run))!));

        var result = service.Read("job-1");

        Assert.That(result, Is.SameAs(expectedJob));
    }

    [Test]
    public void Read_throws_job_not_found_exception_for_unknown_id()
    {
        var service = CreateService(new Mock<IJobFactory>());

        var exception = Assert.Throws<JobNotFoundException>(() => service.Read("unknown"));

        Assert.That(exception!.JobId, Is.EqualTo("unknown"));
        Assert.That(exception.Message, Does.Contain("unknown"));
    }

    [Test]
    public void Read_throws_argument_exception_for_invalid_id()
    {
        var service = CreateService(new Mock<IJobFactory>());

        Assert.Throws<ArgumentNullException>(() => service.Read(null!));
        Assert.Throws<ArgumentException>(() => service.Read("  "));
    }

    [Test]
    public void Find_returns_registered_job()
    {
        var expectedJob = new Mock<IJob>().Object;
        var factory = new Mock<IJobFactory>();
        factory.Setup(item => item.CreateJob(It.IsAny<JobDescription>())).Returns(expectedJob);

        var service = CreateService(factory);
        service.Add(new JobDescription("job-1", null, typeof(TestTarget).GetMethod(nameof(TestTarget.Run))!));

        var result = service.Find("job-1");

        Assert.That(result, Is.SameAs(expectedJob));
    }

    [Test]
    public void Find_returns_null_for_unknown_id()
    {
        var service = CreateService(new Mock<IJobFactory>());

        Assert.That(service.Find("unknown"), Is.Null);
    }

    [Test]
    public void ReadAll_returns_all_registered_jobs()
    {
        var job1 = new Mock<IJob>().Object;
        var job2 = new Mock<IJob>().Object;
        var factory = new Mock<IJobFactory>();
        factory
            .SetupSequence(item => item.CreateJob(It.IsAny<JobDescription>()))
            .Returns(job1)
            .Returns(job2);

        var service = CreateService(factory);
        service.Add(new JobDescription("job-1", null, typeof(TestTarget).GetMethod(nameof(TestTarget.Run))!));
        service.Add(new JobDescription("job-2", null, typeof(TestTarget).GetMethod(nameof(TestTarget.Run))!));

        var result = service.ReadAll();

        Assert.That(result, Is.EquivalentTo(new[] { job1, job2 }));
    }

    [Test]
    public void ReadAll_returns_empty_collection_when_no_jobs_are_registered()
    {
        var service = CreateService(new Mock<IJobFactory>());

        Assert.That(service.ReadAll(), Is.Empty);
    }

    [Test]
    public void Remove_removes_registered_job()
    {
        var factory = new Mock<IJobFactory>();
        factory.Setup(item => item.CreateJob(It.IsAny<JobDescription>())).Returns(new Mock<IJob>().Object);

        var service = CreateService(factory);
        service.Add(new JobDescription("job-1", null, typeof(TestTarget).GetMethod(nameof(TestTarget.Run))!));

        var removed = service.Remove("job-1");

        Assert.That(removed, Is.True);
        Assert.That(service.Find("job-1"), Is.Null);
    }

    [Test]
    public void Remove_returns_false_for_unknown_id()
    {
        var service = CreateService(new Mock<IJobFactory>());

        Assert.That(service.Remove("unknown"), Is.False);
    }

    [Test]
    public void Rename_changes_the_display_name_and_persists_the_definition()
    {
        var method = typeof(TestTarget).GetMethod(nameof(TestTarget.Run))!;
        var factory = new Mock<IJobFactory>();
        factory.Setup(item => item.CreateJob(It.IsAny<JobDescription>())).Returns(new Job("job-1", null, method));
        var definitionStore = new Mock<IJobDefinitionStore>();
        var service = new JobService(Mock.Of<ILogger<JobService>>(), factory.Object, Mock.Of<IJobTaskService>(), definitionStore: definitionStore.Object);
        service.Add(new JobDescription("job-1", null, method));

        var renamed = service.Rename("job-1", "Renamed job");

        Assert.That(renamed, Is.Not.Null);
        Assert.That(renamed!.Name, Is.EqualTo("Renamed job"));
        definitionStore.Verify(item => item.UpsertAsync(
            It.Is<JobDefinitionRecord>(record => record.JobId == "job-1" && record.Name == "Renamed job" && record.Enabled),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void Rename_of_an_unknown_job_returns_null()
    {
        var service = CreateService(new Mock<IJobFactory>());

        Assert.That(service.Rename("unknown", "Name"), Is.Null);
    }

    [Test]
    public void Rename_rejects_an_empty_name()
    {
        var method = typeof(TestTarget).GetMethod(nameof(TestTarget.Run))!;
        var factory = new Mock<IJobFactory>();
        factory.Setup(item => item.CreateJob(It.IsAny<JobDescription>())).Returns(new Job("job-1", null, method));
        var service = new JobService(Mock.Of<ILogger<JobService>>(), factory.Object, Mock.Of<IJobTaskService>());
        service.Add(new JobDescription("job-1", null, method));

        Assert.That(() => service.Rename("job-1", "  "), Throws.TypeOf<ArgumentException>());
    }

    [Test]
    public void SetEnabled_persists_the_definition()
    {
        var method = typeof(TestTarget).GetMethod(nameof(TestTarget.Run))!;
        var factory = new Mock<IJobFactory>();
        factory.Setup(item => item.CreateJob(It.IsAny<JobDescription>())).Returns(new Job("job-1", null, method));
        var definitionStore = new Mock<IJobDefinitionStore>();
        var service = new JobService(Mock.Of<ILogger<JobService>>(), factory.Object, Mock.Of<IJobTaskService>(), definitionStore: definitionStore.Object);
        service.Add(new JobDescription("job-1", null, method));

        service.SetEnabled("job-1", false);

        definitionStore.Verify(item => item.UpsertAsync(
            It.Is<JobDefinitionRecord>(record => record.JobId == "job-1" && record.Name == "job-1" && !record.Enabled),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void SetMaxConcurrency_updates_the_limit_and_persists_the_definition()
    {
        var method = typeof(TestTarget).GetMethod(nameof(TestTarget.Run))!;
        var factory = new Mock<IJobFactory>();
        factory.Setup(item => item.CreateJob(It.IsAny<JobDescription>())).Returns(new Job("job-1", null, method));
        var definitionStore = new Mock<IJobDefinitionStore>();
        var service = new JobService(Mock.Of<ILogger<JobService>>(), factory.Object, Mock.Of<IJobTaskService>(), definitionStore: definitionStore.Object);
        service.Add(new JobDescription("job-1", null, method));

        var updated = service.SetMaxConcurrency("job-1", 3);

        Assert.That(updated, Is.Not.Null);
        Assert.That(updated!.MaxConcurrency, Is.EqualTo(3));
        definitionStore.Verify(item => item.UpsertAsync(
            It.Is<JobDefinitionRecord>(record => record.JobId == "job-1" && record.MaxConcurrency == 3),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void SetMaxConcurrency_clears_the_limit_with_null()
    {
        var method = typeof(TestTarget).GetMethod(nameof(TestTarget.Run))!;
        var factory = new Mock<IJobFactory>();
        factory.Setup(item => item.CreateJob(It.IsAny<JobDescription>())).Returns(new Job("job-1", null, method));
        var service = new JobService(Mock.Of<ILogger<JobService>>(), factory.Object, Mock.Of<IJobTaskService>());
        service.Add(new JobDescription("job-1", null, method));

        service.SetMaxConcurrency("job-1", 2);
        var updated = service.SetMaxConcurrency("job-1", null);

        Assert.That(updated, Is.Not.Null);
        Assert.That(updated!.MaxConcurrency, Is.Null);
    }

    [Test]
    public void SetMaxConcurrency_rejects_a_limit_below_one()
    {
        var method = typeof(TestTarget).GetMethod(nameof(TestTarget.Run))!;
        var factory = new Mock<IJobFactory>();
        factory.Setup(item => item.CreateJob(It.IsAny<JobDescription>())).Returns(new Job("job-1", null, method));
        var service = new JobService(Mock.Of<ILogger<JobService>>(), factory.Object, Mock.Of<IJobTaskService>());
        service.Add(new JobDescription("job-1", null, method));

        Assert.That(() => service.SetMaxConcurrency("job-1", 0), Throws.TypeOf<ArgumentOutOfRangeException>());
    }

    [Test]
    public void SetMaxConcurrency_of_an_unknown_job_returns_null()
    {
        var service = CreateService(new Mock<IJobFactory>());

        Assert.That(service.SetMaxConcurrency("unknown", 2), Is.Null);
    }

    [Test]
    public void SetMaxQueueDepth_updates_the_depth_and_persists_the_definition()
    {
        var method = typeof(TestTarget).GetMethod(nameof(TestTarget.Run))!;
        var factory = new Mock<IJobFactory>();
        factory.Setup(item => item.CreateJob(It.IsAny<JobDescription>())).Returns(new Job("job-1", null, method));
        var definitionStore = new Mock<IJobDefinitionStore>();
        var service = new JobService(Mock.Of<ILogger<JobService>>(), factory.Object, Mock.Of<IJobTaskService>(), definitionStore: definitionStore.Object);
        service.Add(new JobDescription("job-1", null, method));

        var updated = service.SetMaxQueueDepth("job-1", 5);

        Assert.That(updated, Is.Not.Null);
        Assert.That(updated!.MaxQueueDepth, Is.EqualTo(5));
        definitionStore.Verify(item => item.UpsertAsync(
            It.Is<JobDefinitionRecord>(record => record.JobId == "job-1" && record.MaxQueueDepth == 5),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void SetMaxQueueDepth_accepts_zero_for_an_unbounded_queue()
    {
        var method = typeof(TestTarget).GetMethod(nameof(TestTarget.Run))!;
        var factory = new Mock<IJobFactory>();
        factory.Setup(item => item.CreateJob(It.IsAny<JobDescription>())).Returns(new Job("job-1", null, method));
        var service = new JobService(Mock.Of<ILogger<JobService>>(), factory.Object, Mock.Of<IJobTaskService>());
        service.Add(new JobDescription("job-1", null, method));

        var updated = service.SetMaxQueueDepth("job-1", 0);

        Assert.That(updated, Is.Not.Null);
        Assert.That(updated!.MaxQueueDepth, Is.EqualTo(0));
    }

    [Test]
    public void SetMaxQueueDepth_rejects_a_negative_depth()
    {
        var method = typeof(TestTarget).GetMethod(nameof(TestTarget.Run))!;
        var factory = new Mock<IJobFactory>();
        factory.Setup(item => item.CreateJob(It.IsAny<JobDescription>())).Returns(new Job("job-1", null, method));
        var service = new JobService(Mock.Of<ILogger<JobService>>(), factory.Object, Mock.Of<IJobTaskService>());
        service.Add(new JobDescription("job-1", null, method));

        Assert.That(() => service.SetMaxQueueDepth("job-1", -1), Throws.TypeOf<ArgumentOutOfRangeException>());
    }

    [Test]
    public void SetMaxQueueDepth_of_an_unknown_job_returns_null()
    {
        var service = CreateService(new Mock<IJobFactory>());

        Assert.That(service.SetMaxQueueDepth("unknown", 2), Is.Null);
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