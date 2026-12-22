using Invokable.Conditions;
using Invokable.Configuration;
using Invokable.Storages;
using Invokable.Storages.Records;
using Invokable.Observability;
using Invokable.Pipeline;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using Invokable.Service;
namespace Invokable.Test.Service;

public class JobTaskServiceTests
{
    [Test]
    public async Task Execute_delegates_to_execution_service()
    {
        var job = Mock.Of<IJob>();
        var expectedTask = Mock.Of<IJobTask>();

        var executionService = new Mock<IJobTaskExecutionService>();
        executionService.Setup(item => item.Execute(job, It.IsAny<IReadOnlyDictionary<string, object?>>())).Returns(expectedTask);

        var service = new JobTaskService(Mock.Of<ILogger<JobTaskService>>(), executionService.Object);

        var result = service.Execute(job);

        Assert.That(result, Is.SameAs(expectedTask));
        executionService.Verify(item => item.Execute(job), Times.Once);
    }

    [Test]
    public async Task Execute_stores_completed_job_task()
    {
        var job = Mock.Of<IJob>();
        var expectedTask = Mock.Of<IJobTask>();

        var executionService = new Mock<IJobTaskExecutionService>();
        executionService.Setup(item => item.Execute(job, It.IsAny<IReadOnlyDictionary<string, object?>>())).Returns(expectedTask);

        var service = new JobTaskService(Mock.Of<ILogger<JobTaskService>>(), executionService.Object);

        var result = service.Execute(job);

        Assert.That(result, Is.SameAs(expectedTask));
        Assert.That(await service.ReadTasksAsync(job), Is.EquivalentTo(new[] { expectedTask }));
        Assert.That(service.ReadAllTasks(), Is.EquivalentTo(new[] { expectedTask }));
    }

    [Test]
    public async Task ExecuteAsync_stores_completed_job_task()
    {
        var job = Mock.Of<IJob>();
        var expectedTask = Mock.Of<IJobTask>();

        var executionService = new Mock<IJobTaskExecutionService>();
        executionService
            .Setup(item => item.ExecuteAsync(job, It.IsAny<CancellationToken>(), It.IsAny<IReadOnlyDictionary<string, object?>>()))
            .ReturnsAsync(expectedTask);

        var service = new JobTaskService(Mock.Of<ILogger<JobTaskService>>(), executionService.Object);

        var result = await service.ExecuteAsync(job);

        Assert.That(result, Is.SameAs(expectedTask));
        Assert.That(await service.ReadTasksAsync(job), Is.EquivalentTo(new[] { expectedTask }));
        Assert.That(service.ReadAllTasks(), Is.EquivalentTo(new[] { expectedTask }));
    }

    [Test]
    public async Task ReadTasks_separates_tasks_by_job()
    {
        var job1 = Mock.Of<IJob>();
        var job2 = Mock.Of<IJob>();
        var task1 = Mock.Of<IJobTask>();
        var task2 = Mock.Of<IJobTask>();

        var executionService = new Mock<IJobTaskExecutionService>();
        executionService.Setup(item => item.Execute(job1, It.IsAny<IReadOnlyDictionary<string, object?>>())).Returns(task1);
        executionService.Setup(item => item.Execute(job2, It.IsAny<IReadOnlyDictionary<string, object?>>())).Returns(task2);

        var service = new JobTaskService(Mock.Of<ILogger<JobTaskService>>(), executionService.Object);
        service.Execute(job1);
        service.Execute(job2);

        Assert.That(await service.ReadTasksAsync(job1), Is.EquivalentTo(new[] { task1 }));
        Assert.That(await service.ReadTasksAsync(job2), Is.EquivalentTo(new[] { task2 }));
    }

    [Test]
    public async Task ReadTasks_returns_empty_collection_for_job_without_tasks()
    {
        var service = CreateService();

        Assert.That(await service.ReadTasksAsync(Mock.Of<IJob>()), Is.Empty);
    }

    [Test]
    public void ReadTasks_throws_argument_exception_for_null_job()
    {
        var service = CreateService();

        Assert.Throws<ArgumentNullException>(() => service.ReadTasksAsync(null!));
    }

    [Test]
    public void ReadTask_returns_recorded_task_by_id()
    {
        var job = Mock.Of<IJob>();
        var jobTaskId = Guid.NewGuid();
        var expectedTask = new Mock<IJobTask>();
        expectedTask.Setup(item => item.JobTaskId).Returns(jobTaskId);

        var executionService = new Mock<IJobTaskExecutionService>();
        executionService.Setup(item => item.Execute(job, It.IsAny<IReadOnlyDictionary<string, object?>>())).Returns(expectedTask.Object);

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
        executionService.Setup(item => item.Execute(job, It.IsAny<IReadOnlyDictionary<string, object?>>())).Returns(expectedTask.Object);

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
        executionService.Setup(item => item.Execute(job1, It.IsAny<IReadOnlyDictionary<string, object?>>())).Returns(task1);
        executionService.Setup(item => item.Execute(job2, It.IsAny<IReadOnlyDictionary<string, object?>>())).Returns(expectedTask.Object);

        var service = new JobTaskService(Mock.Of<ILogger<JobTaskService>>(), executionService.Object);
        service.Execute(job1);
        service.Execute(job2);

        var result = service.FindTask(jobTaskId);

        Assert.That(result, Is.SameAs(expectedTask.Object));
    }

    [Test]
    public async Task Cancel_requests_cancellation_of_a_running_job_task()
    {
        var target = new TestTarget();
        var job = new Job("job-1", target, typeof(TestTarget).GetMethod(nameof(TestTarget.RunUntilCancelled))!);
        var service = new JobTaskService(Mock.Of<ILogger<JobTaskService>>(), CreateExecutionService());

        var jobTask = await service.ExecuteAsync(job);
        await target.Started.Task;

        Assert.That(service.Cancel(jobTask), Is.True);
        await jobTask.Task;

        Assert.That(jobTask.Status.Status, Is.EqualTo(JobTaskStatusEnum.Cancelled));
    }

    [Test]
    public async Task Cancel_returns_false_for_a_finished_job_task()
    {
        var job = new Job("job-1", new TestTarget(), typeof(TestTarget).GetMethod(nameof(TestTarget.Run))!);
        var service = new JobTaskService(Mock.Of<ILogger<JobTaskService>>(), CreateExecutionService());

        var jobTask = await service.ExecuteAsync(job);
        await jobTask.Task;

        Assert.That(jobTask.Status.Status, Is.EqualTo(JobTaskStatusEnum.Completed));
        Assert.That(service.Cancel(jobTask), Is.False);
    }

    [Test]
    public async Task CancelWait_cancels_and_returns_the_finished_job_task()
    {
        var target = new TestTarget();
        var job = new Job("job-1", target, typeof(TestTarget).GetMethod(nameof(TestTarget.RunUntilCancelled))!);
        var service = new JobTaskService(Mock.Of<ILogger<JobTaskService>>(), CreateExecutionService());

        var jobTask = await service.ExecuteAsync(job);
        await target.Started.Task;

        var finished = await service.CancelWait(jobTask);

        Assert.That(finished, Is.SameAs(jobTask));
        Assert.That(finished.Status.Status, Is.EqualTo(JobTaskStatusEnum.Cancelled));
    }

    [Test]
    public async Task Cancel_cancels_a_queued_job_task()
    {
        var target = new TestTarget();
        var job = new Job("job-1", target, typeof(TestTarget).GetMethod(nameof(TestTarget.RunUntilReleased))!)
        {
            MaxConcurrency = 1,
            MaxQueueDepth = 0
        };
        var service = new JobTaskService(Mock.Of<ILogger<JobTaskService>>(), CreateExecutionService());

        var first = await service.ExecuteAsync(job);
        await target.Started.Task;
        var second = await service.ExecuteAsync(job);

        Assert.That(service.Cancel(second), Is.True);

        target.Release.TrySetResult(true);
        await first.Task;
        await second.Task;

        Assert.That(first.Status.Status, Is.EqualTo(JobTaskStatusEnum.Completed));
        Assert.That(second.Status.Status, Is.EqualTo(JobTaskStatusEnum.Cancelled));
    }

    [Test]
    public async Task ExecuteAsync_publishes_a_queued_event_when_the_recorded_task_waits_for_its_start()
    {
        var job = Mock.Of<IJob>();
        var jobTask = new Mock<IJobTask>();
        jobTask.SetupGet(item => item.Status).Returns(new JobTaskStatus(JobTaskStatusEnum.Pending, string.Empty));
        jobTask.SetupGet(item => item.JobTaskId).Returns(Guid.NewGuid());
        var executionService = new Mock<IJobTaskExecutionService>();
        executionService
            .Setup(item => item.ExecuteAsync(job, It.IsAny<CancellationToken>(), It.IsAny<IReadOnlyDictionary<string, object?>>()))
            .ReturnsAsync(jobTask.Object);
        var eventPublisher = new Mock<IInvokableEventPublisher>();
        var service = new JobTaskService(Mock.Of<ILogger<JobTaskService>>(), executionService.Object, eventPublisher.Object);

        await service.ExecuteAsync(job);

        await VerifyQueuedEventPublishedAsync(eventPublisher, executionEvent =>
            executionEvent.Type == JobExecutionEventType.Queued && executionEvent.JobTask == jobTask.Object && executionEvent.Context == null);
    }

    [Test]
    public async Task Execute_does_not_publish_a_queued_event_when_the_task_already_finished_synchronously()
    {
        var job = Mock.Of<IJob>();
        var jobTask = new Mock<IJobTask>();
        jobTask.SetupGet(item => item.Status).Returns(new JobTaskStatus(JobTaskStatusEnum.Completed, string.Empty));
        jobTask.SetupGet(item => item.JobTaskId).Returns(Guid.NewGuid());
        var executionService = new Mock<IJobTaskExecutionService>();
        executionService
            .Setup(item => item.Execute(job, It.IsAny<IReadOnlyDictionary<string, object?>>()))
            .Returns(jobTask.Object);
        var eventPublisher = new Mock<IInvokableEventPublisher>();
        var service = new JobTaskService(Mock.Of<ILogger<JobTaskService>>(), executionService.Object, eventPublisher.Object);

        service.Execute(job);
        await Task.Delay(50);

        eventPublisher.Verify(item => item.PublishAsync(It.Is<JobExecutionEvent>(executionEvent => executionEvent.Type == JobExecutionEventType.Queued), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task ExecuteAsync_evicts_the_oldest_finished_tasks_beyond_the_cache_limit()
    {
        var job = Mock.Of<IJob>();
        var journalService = new Mock<IJobTaskJournalService>();
        var options = new JobTaskCacheOptions { MaxJobTaskCache = 2 };

        var first = CreateFinishedTask(job, DateTime.UtcNow.AddMinutes(-3), Guid.NewGuid());
        var second = CreateFinishedTask(job, DateTime.UtcNow.AddMinutes(-2), Guid.NewGuid());
        var third = CreateFinishedTask(job, DateTime.UtcNow.AddMinutes(-1), Guid.NewGuid());
        var executionService = new Mock<IJobTaskExecutionService>();
        var queue = new Queue<IJobTask>(new[] { first.Object, second.Object, third.Object });
        executionService
            .Setup(item => item.ExecuteAsync(job, It.IsAny<CancellationToken>(), It.IsAny<IReadOnlyDictionary<string, object?>>()))
            .ReturnsAsync(() => queue.Dequeue());

        var service = new JobTaskService(Mock.Of<ILogger<JobTaskService>>(), executionService.Object, null, journalService.Object, options);

        await service.ExecuteAsync(job);
        await service.ExecuteAsync(job);
        await service.ExecuteAsync(job);

        var tasks = await service.ReadTasksAsync(job);
        Assert.That(tasks.Select(item => item.JobTaskId), Is.EqualTo(new[] { second.Object.JobTaskId, third.Object.JobTaskId }));
        journalService.Verify(item => item.Discard(first.Object.JobTaskId), Times.Once);
        journalService.Verify(item => item.Discard(second.Object.JobTaskId), Times.Never);
    }

    [Test]
    public async Task ExecuteAsync_never_evicts_running_or_pending_tasks_beyond_the_cache_limit()
    {
        var job = Mock.Of<IJob>();
        var journalService = new Mock<IJobTaskJournalService>();
        var options = new JobTaskCacheOptions { MaxJobTaskCache = 2 };

        var running = new Mock<IJobTask>();
        running.SetupGet(item => item.Status).Returns(new JobTaskStatus(JobTaskStatusEnum.Running, string.Empty));
        running.SetupGet(item => item.SignalDate).Returns(DateTime.UtcNow.AddMinutes(-3));
        running.SetupGet(item => item.JobTaskId).Returns(Guid.NewGuid());

        var oldestFinished = CreateFinishedTask(job, DateTime.UtcNow.AddMinutes(-2), Guid.NewGuid());
        var newestFinished = CreateFinishedTask(job, DateTime.UtcNow.AddMinutes(-1), Guid.NewGuid());

        var executionService = new Mock<IJobTaskExecutionService>();
        var queue = new Queue<IJobTask>(new[] { running.Object, oldestFinished.Object, newestFinished.Object });
        executionService
            .Setup(item => item.ExecuteAsync(job, It.IsAny<CancellationToken>(), It.IsAny<IReadOnlyDictionary<string, object?>>()))
            .ReturnsAsync(() => queue.Dequeue());

        var service = new JobTaskService(Mock.Of<ILogger<JobTaskService>>(), executionService.Object, null, journalService.Object, options);

        await service.ExecuteAsync(job);
        await service.ExecuteAsync(job);
        await service.ExecuteAsync(job);

        var tasks = await service.ReadTasksAsync(job);
        Assert.That(tasks.Count, Is.EqualTo(2));
        Assert.That(tasks.Any(item => item.JobTaskId == running.Object.JobTaskId), Is.True);
        Assert.That(tasks.Any(item => item.JobTaskId == oldestFinished.Object.JobTaskId), Is.False);
    }

    [Test]
    public async Task ExecuteAsync_keeps_every_task_when_the_cache_is_unlimited()
    {
        var job = Mock.Of<IJob>();
        var journalService = new Mock<IJobTaskJournalService>();

        var executionService = new Mock<IJobTaskExecutionService>();
        var queue = new Queue<IJobTask>(new[]
        {
            CreateFinishedTask(job, DateTime.UtcNow.AddMinutes(-3), Guid.NewGuid()).Object,
            CreateFinishedTask(job, DateTime.UtcNow.AddMinutes(-2), Guid.NewGuid()).Object,
            CreateFinishedTask(job, DateTime.UtcNow.AddMinutes(-1), Guid.NewGuid()).Object
        });
        executionService
            .Setup(item => item.ExecuteAsync(job, It.IsAny<CancellationToken>(), It.IsAny<IReadOnlyDictionary<string, object?>>()))
            .ReturnsAsync(() => queue.Dequeue());

        var service = new JobTaskService(Mock.Of<ILogger<JobTaskService>>(), executionService.Object, null, journalService.Object);

        await service.ExecuteAsync(job);
        await service.ExecuteAsync(job);
        await service.ExecuteAsync(job);

        Assert.That(await service.ReadTasksAsync(job), Has.Count.EqualTo(3));
        journalService.Verify(item => item.Discard(It.IsAny<Guid>()), Times.Never);
    }

    [Test]
    public async Task ExecuteAsync_removes_finished_tasks_older_than_the_configured_retention_span()
    {
        var job = Mock.Of<IJob>();
        var journalService = new Mock<IJobTaskJournalService>();
        var options = new JobTaskCacheOptions { RemoveTasksAfter = TimeSpan.FromHours(1) };

        var oldest = CreateFinishedTask(job, DateTime.UtcNow.AddHours(-3), Guid.NewGuid());
        var aged = CreateFinishedTask(job, DateTime.UtcNow.AddMinutes(-90), Guid.NewGuid());
        var fresh = CreateFinishedTask(job, DateTime.UtcNow.AddMinutes(-30), Guid.NewGuid());
        var executionService = new Mock<IJobTaskExecutionService>();
        var queue = new Queue<IJobTask>(new[] { oldest.Object, aged.Object, fresh.Object });
        executionService
            .Setup(item => item.ExecuteAsync(job, It.IsAny<CancellationToken>(), It.IsAny<IReadOnlyDictionary<string, object?>>()))
            .ReturnsAsync(() => queue.Dequeue());

        var service = new JobTaskService(Mock.Of<ILogger<JobTaskService>>(), executionService.Object, null, journalService.Object, options);

        await service.ExecuteAsync(job);
        await service.ExecuteAsync(job);
        await service.ExecuteAsync(job);

        var tasks = await service.ReadTasksAsync(job);
        Assert.That(tasks.Select(item => item.JobTaskId), Is.EqualTo(new[] { fresh.Object.JobTaskId }));
        journalService.Verify(item => item.Discard(oldest.Object.JobTaskId), Times.Once);
        journalService.Verify(item => item.Discard(aged.Object.JobTaskId), Times.Once);
    }

    [Test]
    public async Task RemoveTasksOlderThan_removes_finished_tasks_and_returns_the_removed_count()
    {
        var job = Mock.Of<IJob>();
        var journalService = new Mock<IJobTaskJournalService>();

        var oldest = CreateFinishedTask(job, DateTime.UtcNow.AddHours(-3), Guid.NewGuid());
        var aged = CreateFinishedTask(job, DateTime.UtcNow.AddHours(-2), Guid.NewGuid());
        var fresh = CreateFinishedTask(job, DateTime.UtcNow.AddMinutes(-30), Guid.NewGuid());
        var executionService = new Mock<IJobTaskExecutionService>();
        var queue = new Queue<IJobTask>(new[] { oldest.Object, aged.Object, fresh.Object });
        executionService
            .Setup(item => item.ExecuteAsync(job, It.IsAny<CancellationToken>(), It.IsAny<IReadOnlyDictionary<string, object?>>()))
            .ReturnsAsync(() => queue.Dequeue());

        var service = new JobTaskService(Mock.Of<ILogger<JobTaskService>>(), executionService.Object, null, journalService.Object);

        await service.ExecuteAsync(job);
        await service.ExecuteAsync(job);
        await service.ExecuteAsync(job);

        var removed = service.RemoveTasksOlderThan(TimeSpan.FromHours(1));

        Assert.That(removed, Is.EqualTo(2));
        var tasks = await service.ReadTasksAsync(job);
        Assert.That(tasks.Select(item => item.JobTaskId), Is.EqualTo(new[] { fresh.Object.JobTaskId }));
        journalService.Verify(item => item.Discard(oldest.Object.JobTaskId), Times.Once);
        journalService.Verify(item => item.Discard(aged.Object.JobTaskId), Times.Once);
    }

    [Test]
    public async Task RemoveTasksOlderThan_never_removes_running_tasks()
    {
        var job = Mock.Of<IJob>();
        var running = new Mock<IJobTask>();
        running.SetupGet(item => item.Status).Returns(new JobTaskStatus(JobTaskStatusEnum.Running, string.Empty));
        running.SetupGet(item => item.SignalDate).Returns(DateTime.UtcNow.AddHours(-5));
        running.SetupGet(item => item.JobTaskId).Returns(Guid.NewGuid());

        var finished = CreateFinishedTask(job, DateTime.UtcNow.AddHours(-4), Guid.NewGuid());
        var executionService = new Mock<IJobTaskExecutionService>();
        var queue = new Queue<IJobTask>(new[] { running.Object, finished.Object });
        executionService
            .Setup(item => item.ExecuteAsync(job, It.IsAny<CancellationToken>(), It.IsAny<IReadOnlyDictionary<string, object?>>()))
            .ReturnsAsync(() => queue.Dequeue());

        var service = new JobTaskService(Mock.Of<ILogger<JobTaskService>>(), executionService.Object);

        await service.ExecuteAsync(job);
        await service.ExecuteAsync(job);

        var removed = service.RemoveTasksOlderThan(TimeSpan.FromMinutes(1));

        Assert.That(removed, Is.EqualTo(1));
        var tasks = await service.ReadTasksAsync(job);
        Assert.That(tasks.Single().JobTaskId, Is.EqualTo(running.Object.JobTaskId));
    }

    [Test]
    public void RemoveTasksOlderThan_throws_for_a_negative_age()
    {
        var service = new JobTaskService(Mock.Of<ILogger<JobTaskService>>(), new Mock<IJobTaskExecutionService>().Object);

        Assert.That(() => service.RemoveTasksOlderThan(TimeSpan.FromMinutes(-1)), Throws.TypeOf<ArgumentOutOfRangeException>());
    }

    [Test]
    public async Task ReadTasksAsync_merges_persisted_history_with_cached_tasks()
    {
        var job = new Mock<IJob>();
        job.SetupGet(item => item.Id).Returns("job-1");
        var cachedId = Guid.NewGuid();
        var historicalId = Guid.NewGuid();

        var cachedTask = CreateFinishedTask(job.Object, DateTime.UtcNow.AddMinutes(-1), cachedId);
        var executionService = new Mock<IJobTaskExecutionService>();
        var queue = new Queue<IJobTask>(new[] { cachedTask.Object });
        executionService
            .Setup(item => item.ExecuteAsync(job.Object, It.IsAny<CancellationToken>(), It.IsAny<IReadOnlyDictionary<string, object?>>()))
            .ReturnsAsync(() => queue.Dequeue());

        var store = new Mock<IJobTaskStore>();
        store
            .Setup(item => item.ReadByJobAsync("job-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new JobTaskRecord(cachedId, "job-1", DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow, JobTaskStatusEnum.Completed, "done", null, 1, null),
                new JobTaskRecord(historicalId, "job-1", DateTime.UtcNow.AddHours(-5), DateTime.UtcNow.AddHours(-5), DateTime.UtcNow.AddHours(-4), JobTaskStatusEnum.Failed, "ancient failure", null, 2, null)
            });

        var service = new JobTaskService(Mock.Of<ILogger<JobTaskService>>(), executionService.Object, null, null, null, store.Object);

        await service.ExecuteAsync(job.Object);

        var tasks = await service.ReadTasksAsync(job.Object);

        Assert.That(tasks, Has.Count.EqualTo(2), "The cached task must win the dedup against its own store copy.");
        Assert.That(tasks.Any(task => task.JobTaskId == cachedId), Is.True);
        var historical = tasks.First(task => task.JobTaskId == historicalId);
        Assert.That(historical.Status.Status, Is.EqualTo(JobTaskStatusEnum.Failed));
        Assert.That(historical.Status.Message, Is.EqualTo("ancient failure"));
        Assert.That(historical.Result, Is.EqualTo(2));
    }

    [Test]
    public async Task Eviction_keeps_persisted_history_readable()
    {
        var job = new Mock<IJob>();
        job.SetupGet(item => item.Id).Returns("job-1");
        var journalService = new Mock<IJobTaskJournalService>();
        var options = new JobTaskCacheOptions { MaxJobTaskCache = 1 };

        var older = CreateFinishedTask(job.Object, DateTime.UtcNow.AddMinutes(-2), Guid.NewGuid());
        var newer = CreateFinishedTask(job.Object, DateTime.UtcNow.AddMinutes(-1), Guid.NewGuid());
        var executionService = new Mock<IJobTaskExecutionService>();
        var queue = new Queue<IJobTask>(new[] { older.Object, newer.Object });
        executionService
            .Setup(item => item.ExecuteAsync(job.Object, It.IsAny<CancellationToken>(), It.IsAny<IReadOnlyDictionary<string, object?>>()))
            .ReturnsAsync(() => queue.Dequeue());

        var store = new Mock<IJobTaskStore>();
        store
            .Setup(item => item.ReadByJobAsync("job-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new JobTaskRecord(older.Object.JobTaskId, "job-1", older.Object.SignalDate, DateTime.UtcNow.AddMinutes(-2), DateTime.UtcNow.AddMinutes(-2), JobTaskStatusEnum.Completed, "older done", null, 1, null),
                new JobTaskRecord(newer.Object.JobTaskId, "job-1", newer.Object.SignalDate, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow, JobTaskStatusEnum.Completed, "newer done", null, 2, null)
            });

        var service = new JobTaskService(Mock.Of<ILogger<JobTaskService>>(), executionService.Object, null, journalService.Object, options, store.Object);

        await service.ExecuteAsync(job.Object);
        await service.ExecuteAsync(job.Object);

        var cacheTasks = await service.ReadTasksAsync(job.Object);
        Assert.That(cacheTasks.Count, Is.EqualTo(2), "The evicted task stays readable through the store merge.");
        Assert.That(cacheTasks.Any(task => task.JobTaskId == older.Object.JobTaskId), Is.True);

        journalService.Verify(item => item.Discard(older.Object.JobTaskId), Times.Once);
    }

    private static Mock<IJobTask> CreateFinishedTask(IJob job, DateTime signalDate, Guid jobTaskId)
    {
        var task = new Mock<IJobTask>();
        task.SetupGet(item => item.Status).Returns(new JobTaskStatus(JobTaskStatusEnum.Completed, string.Empty));
        task.SetupGet(item => item.SignalDate).Returns(signalDate);
        task.SetupGet(item => item.JobTaskId).Returns(jobTaskId);
        return task;
    }

    private static async Task VerifyQueuedEventPublishedAsync(Mock<IInvokableEventPublisher> eventPublisher, Func<JobExecutionEvent, bool> matches)
    {
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (true)
        {
            try
            {
                eventPublisher.Verify(item => item.PublishAsync(It.Is<JobExecutionEvent>(executionEvent => matches(executionEvent)), It.IsAny<CancellationToken>()), Times.Once);
                return;
            }
            catch (MockException) when (DateTime.UtcNow < deadline)
            {
                await Task.Delay(20);
            }
        }
    }

    private static JobTaskService CreateService()
    {
        return new JobTaskService(Mock.Of<ILogger<JobTaskService>>(), new Mock<IJobTaskExecutionService>().Object);
    }

    private static JobTaskExecutionService CreateExecutionService()
    {
        var scope = new Mock<IServiceScope>();
        var scopeFactory = new Mock<IServiceScopeFactory>();
        scope.SetupGet(item => item.ServiceProvider).Returns(Mock.Of<IServiceProvider>());
        scopeFactory.Setup(item => item.CreateScope()).Returns(scope.Object);

        var executionConditionService = new Mock<IJobExecutionConditionService>();
        executionConditionService
            .Setup(item => item.CheckExecutionConditionsAsync(It.IsAny<IJobExecutionContext>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ExecutionConditionResult.Ready);

        var executionPipelineService = new Mock<IJobExecutionPipelineService>();
        executionPipelineService
            .Setup(item => item.ExecuteAsync(
                It.IsAny<IJobExecutionContext>(),
                It.IsAny<AsyncExecutionDelegate>(),
                It.IsAny<CancellationToken>()))
            .Returns<IJobExecutionContext, AsyncExecutionDelegate, CancellationToken>((_, terminal, _) => terminal());

        return new JobTaskExecutionService(
            Mock.Of<ILogger<JobTaskExecutionService>>(),
            scopeFactory.Object,
            executionConditionService.Object,
            executionPipelineService.Object,
            new JobTargetObjectCacheService(Mock.Of<IServiceProvider>()),
            new JobQueueService(),
            new JobTaskJournalService(NullLogger<JobTaskJournalService>.Instance));
    }

    private sealed class TestTarget
    {
        public TaskCompletionSource<bool> Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource<bool> Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void Run()
        {
        }

        public async Task RunUntilCancelled(CancellationToken cancellationToken)
        {
            Started.TrySetResult(true);
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        }

        public async Task RunUntilReleased()
        {
            Started.TrySetResult(true);
            await Release.Task;
        }
    }
}
