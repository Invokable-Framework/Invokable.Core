using Invokable.Observability;
using Invokable.Storages;
using Invokable.Storages.Records;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NUnit.Framework;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using Invokable.Service;
namespace Invokable.Test.Service;

public class JobTaskJournalServiceTests
{
    [Test]
    public async Task Record_updates_the_live_journal_and_publishes_a_journal_event()
    {
        var job = new Job("job-1", new TestTarget(), typeof(TestTarget).GetMethod(nameof(TestTarget.Run))!);
        var jobTask = new JobTask(job);
        var handler = new CapturingJournalHandler();
        var service = CreateService(handler);

        var entry = new JobTaskJournalEntry(DateTime.UtcNow, LogLevel.Information, "hello journal");
        service.Record(jobTask, entry);

        var entries = await service.ReadEntriesAsync(jobTask.JobTaskId);
        Assert.That(entries, Has.Count.EqualTo(1));
        Assert.That(entries[0].Message, Is.EqualTo("hello journal"));

        var journalEvent = await handler.Completion.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.That(journalEvent.JobTask, Is.SameAs(jobTask));
        Assert.That(journalEvent.Job, Is.SameAs(job));
        Assert.That(journalEvent.Entry.Message, Is.EqualTo("hello journal"));
    }

    [Test]
    public async Task ReadEntries_returns_the_entries_of_one_task_in_recording_order_and_isolated_per_task()
    {
        var job = new Job("job-1", new TestTarget(), typeof(TestTarget).GetMethod(nameof(TestTarget.Run))!);
        var firstTask = new JobTask(job);
        var secondTask = new JobTask(job);
        var service = CreateService(new CapturingJournalHandler());

        service.Record(firstTask, new JobTaskJournalEntry(DateTime.UtcNow, LogLevel.Information, "first-1"));
        service.Record(firstTask, new JobTaskJournalEntry(DateTime.UtcNow, LogLevel.Warning, "first-2"));
        service.Record(secondTask, new JobTaskJournalEntry(DateTime.UtcNow, LogLevel.Error, "second-1"));

        var firstEntries = await service.ReadEntriesAsync(firstTask.JobTaskId);
        Assert.That(firstEntries.Select(entry => entry.Message), Is.EqualTo(new[] { "first-1", "first-2" }));

        var secondEntries = await service.ReadEntriesAsync(secondTask.JobTaskId);
        Assert.That(secondEntries.Select(entry => entry.Message), Is.EqualTo(new[] { "second-1" }));
    }

    [Test]
    public async Task ReadEntries_of_an_unknown_job_task_returns_an_empty_collection()
    {
        var service = CreateService(new CapturingJournalHandler());

        Assert.That(await service.ReadEntriesAsync(Guid.NewGuid()), Is.Empty);
    }

    [Test]
    public async Task Discard_removes_the_cached_entries_of_a_job_task()
    {
        var job = new Job("job-1", new TestTarget(), typeof(TestTarget).GetMethod(nameof(TestTarget.Run))!);
        var jobTask = new JobTask(job);
        var service = CreateService(new CapturingJournalHandler());

        service.Record(jobTask, new JobTaskJournalEntry(DateTime.UtcNow, LogLevel.Information, "cached"));
        Assert.That(await service.ReadEntriesAsync(jobTask.JobTaskId), Is.Not.Empty);

        service.Discard(jobTask.JobTaskId);

        Assert.That(await service.ReadEntriesAsync(jobTask.JobTaskId), Is.Empty);
    }

    [Test]
    public async Task Record_hands_records_to_the_registered_store_in_recording_order()
    {
        var records = new List<JobTaskJournalRecord>();
        var store = new Mock<IJobTaskJournalStore>();
        store
            .Setup(item => item.AppendAsync(It.IsAny<JobTaskJournalRecord>(), It.IsAny<CancellationToken>()))
            .Callback<JobTaskJournalRecord, CancellationToken>((record, _) => records.Add(record))
            .Returns(Task.CompletedTask);

        var job = new Job("job-1", new TestTarget(), typeof(TestTarget).GetMethod(nameof(TestTarget.Run))!);
        var jobTask = new JobTask(job);
        var service = new JobTaskJournalService(NullLogger<JobTaskJournalService>.Instance, null, store.Object);

        service.Record(jobTask, new JobTaskJournalEntry(DateTime.UtcNow, LogLevel.Information, "first"));
        service.Record(jobTask, new JobTaskJournalEntry(DateTime.UtcNow, LogLevel.Warning, "second"));
        service.Dispose();

        Assert.That(records.Select(record => record.Message), Is.EqualTo(new[] { "first", "second" }));
        Assert.That(records.All(record => record.JobId == "job-1"), Is.True);
        Assert.That(records.All(record => record.JobTaskId == jobTask.JobTaskId), Is.True);
    }

    [Test]
    public async Task ReadEntriesAsync_falls_back_to_the_store_for_tasks_without_a_buffer()
    {
        var jobTaskId = Guid.NewGuid();
        var store = new Mock<IJobTaskJournalStore>();
        store
            .Setup(item => item.ReadAsync(jobTaskId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new JobTaskJournalRecord("job-1", jobTaskId, DateTime.UtcNow, LogLevel.Error, "from store", "System.Exception: boom") });
        var service = new JobTaskJournalService(NullLogger<JobTaskJournalService>.Instance, null, store.Object);

        var entries = await service.ReadEntriesAsync(jobTaskId);

        Assert.That(entries, Has.Count.EqualTo(1));
        Assert.That(entries[0].Message, Is.EqualTo("from store"));
        Assert.That(entries[0].StackTrace, Is.EqualTo("System.Exception: boom"));
    }

    [Test]
    public async Task ReadEntriesAsync_prefers_the_buffer_over_the_store_for_live_tasks()
    {
        var job = new Job("job-1", new TestTarget(), typeof(TestTarget).GetMethod(nameof(TestTarget.Run))!);
        var jobTask = new JobTask(job);
        var store = new Mock<IJobTaskJournalStore>();
        store
            .Setup(item => item.ReadAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new JobTaskJournalRecord("job-1", jobTask.JobTaskId, DateTime.UtcNow, LogLevel.Error, "stale store entry", null) });
        var service = new JobTaskJournalService(NullLogger<JobTaskJournalService>.Instance, null, store.Object);

        service.Record(jobTask, new JobTaskJournalEntry(DateTime.UtcNow, LogLevel.Information, "fresh buffer entry"));

        var entries = await service.ReadEntriesAsync(jobTask.JobTaskId);

        Assert.That(entries.Select(entry => entry.Message), Is.EqualTo(new[] { "fresh buffer entry" }));
    }

    private static JobTaskJournalService CreateService(CapturingJournalHandler handler)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IInvokableEventHandler<JobTaskJournalEvent>>(handler);
        var eventPublisher = new InvokableEventPublisher(services.BuildServiceProvider(), NullLogger<InvokableEventPublisher>.Instance);

        return new JobTaskJournalService(NullLogger<JobTaskJournalService>.Instance, eventPublisher);
    }

    private sealed class CapturingJournalHandler : IInvokableEventHandler<JobTaskJournalEvent>
    {
        public TaskCompletionSource<JobTaskJournalEvent> Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task HandleAsync(JobTaskJournalEvent @event, CancellationToken cancellationToken)
        {
            Completion.TrySetResult(@event);
            return Task.CompletedTask;
        }
    }

    private sealed class TestTarget
    {
        public void Run()
        {
        }
    }
}
