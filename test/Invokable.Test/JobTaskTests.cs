using Microsoft.Extensions.Logging;

namespace Invokable;

public class JobTaskTests
{
    [Test]
    public void Constructor_stores_job_and_starts_pending()
    {
        var job = new Job("job-1", null, typeof(JobTaskTests).GetMethod(nameof(Constructor_stores_job_and_starts_pending))!);

        var task = new JobTask(job);
        var secondTask = new JobTask(job);

        Assert.That(task.Job, Is.SameAs(job));
        Assert.That(task.JobTaskId, Is.Not.EqualTo(Guid.Empty));
        Assert.That(task.JobTaskId, Is.Not.EqualTo(secondTask.JobTaskId));
        Assert.That(task.SignalDate, Is.Not.EqualTo(default(DateTime)));
        Assert.That(task.StartDate, Is.Null);
        Assert.That(task.EndDate, Is.Null);
        Assert.That(task.ExecutionDuration, Is.Null);
        Assert.That(task.TotalDuration, Is.Null);
        Assert.That(task.Status, Is.EqualTo(JobTaskStatus.Pending));
    }

    [Test]
    public void Journal_is_empty_by_default()
    {
        var job = new Job("job-1", null, typeof(JobTaskTests).GetMethod(nameof(Journal_is_empty_by_default))!);

        var task = new JobTask(job);

        Assert.That(task.Journal, Is.Empty);
    }

    [Test]
    public void Task_and_cancellation_token_are_available_before_execution()
    {
        var job = new Job("job-1", null, typeof(JobTaskTests).GetMethod(nameof(Task_and_cancellation_token_are_available_before_execution))!);

        var task = new JobTask(job);

        Assert.That(task.Task.IsCompleted, Is.False);
        Assert.That(task.CancellationToken, Is.EqualTo(CancellationToken.None));
        Assert.That(task.Arguments, Is.Empty);
    }

    [Test]
    public void AddJournalEntry_records_entries()
    {
        var job = new Job("job-1", null, typeof(JobTaskTests).GetMethod(nameof(AddJournalEntry_records_entries))!);
        var task = new JobTask(job);
        var timestamp = DateTime.UtcNow;

        task.AddJournalEntry(timestamp, LogLevel.Information, "hello");

        Assert.That(task.Journal, Has.Count.EqualTo(1));
        Assert.That(task.Journal[0].Timestamp, Is.EqualTo(timestamp));
        Assert.That(task.Journal[0].Level, Is.EqualTo(LogLevel.Information));
        Assert.That(task.Journal[0].Message, Is.EqualTo("hello"));
    }

    [Test]
    public void State_is_null_by_default_and_settable()
    {
        var job = new Job("job-1", null, typeof(JobTaskTests).GetMethod(nameof(State_is_null_by_default_and_settable))!);
        var task = new JobTask(job);

        Assert.That(task.State, Is.Null);

        task.State = "processing";

        Assert.That(task.State, Is.EqualTo("processing"));
    }
}