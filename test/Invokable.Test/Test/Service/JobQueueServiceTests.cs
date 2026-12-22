using Moq;
using System.Collections.Generic;
using System.Threading;

using Invokable.Service;
namespace Invokable.Test.Service;

public class JobQueueServiceTests
{
    [Test]
    public void Admit_starts_immediately_when_a_slot_is_free()
    {
        var job = CreateJob(maxConcurrency: 1, maxQueueDepth: 0);
        var queue = new JobQueueService();
        var started = 0;

        var admission = queue.Admit(job, Mock.Of<IJobTask>(), new CancellationTokenSource(), () => started++);

        Assert.That(admission, Is.EqualTo(JobQueueAdmission.Started));
        Assert.That(started, Is.EqualTo(1));
        Assert.That(queue.ReadRunningCount(job), Is.EqualTo(1));
    }

    [Test]
    public void Admit_queues_excess_executions_and_starts_them_on_completion()
    {
        var job = CreateJob(maxConcurrency: 1, maxQueueDepth: 0);
        var queue = new JobQueueService();
        var started = 0;

        Assert.That(queue.Admit(job, Mock.Of<IJobTask>(), new CancellationTokenSource(), () => started++), Is.EqualTo(JobQueueAdmission.Started));
        Assert.That(queue.Admit(job, Mock.Of<IJobTask>(), new CancellationTokenSource(), () => started++), Is.EqualTo(JobQueueAdmission.Queued));
        Assert.That(started, Is.EqualTo(1));
        Assert.That(queue.ReadQueueLength(job), Is.EqualTo(1));

        queue.OnExecutionCompleted(job);

        Assert.That(started, Is.EqualTo(2));
        Assert.That(queue.ReadQueueLength(job), Is.EqualTo(0));
        Assert.That(queue.ReadRunningCount(job), Is.EqualTo(1));

        queue.OnExecutionCompleted(job);
        Assert.That(started, Is.EqualTo(2));
        Assert.That(queue.ReadRunningCount(job), Is.EqualTo(0));
    }

    [Test]
    public void Admit_starts_waiting_executions_in_arrival_order()
    {
        var job = CreateJob(maxConcurrency: 1, maxQueueDepth: 0);
        var queue = new JobQueueService();
        var started = new List<string>();

        queue.Admit(job, Mock.Of<IJobTask>(), new CancellationTokenSource(), () => started.Add("first"));
        queue.Admit(job, Mock.Of<IJobTask>(), new CancellationTokenSource(), () => started.Add("second"));
        queue.Admit(job, Mock.Of<IJobTask>(), new CancellationTokenSource(), () => started.Add("third"));

        queue.OnExecutionCompleted(job);
        queue.OnExecutionCompleted(job);

        Assert.That(started, Is.EqualTo(new[] { "first", "second", "third" }));
    }

    [Test]
    public void Admit_skips_when_the_bounded_queue_is_full()
    {
        var job = CreateJob(maxConcurrency: 1, maxQueueDepth: 1);
        var queue = new JobQueueService();
        var started = 0;

        Assert.That(queue.Admit(job, Mock.Of<IJobTask>(), new CancellationTokenSource(), () => started++), Is.EqualTo(JobQueueAdmission.Started));
        Assert.That(queue.Admit(job, Mock.Of<IJobTask>(), new CancellationTokenSource(), () => started++), Is.EqualTo(JobQueueAdmission.Queued));

        var admission = queue.Admit(job, Mock.Of<IJobTask>(), new CancellationTokenSource(), () => started++);

        Assert.That(admission, Is.EqualTo(JobQueueAdmission.Skipped));
        Assert.That(started, Is.EqualTo(1));
        Assert.That(queue.ReadQueueLength(job), Is.EqualTo(1));
    }

    [Test]
    public void Admit_skips_when_no_queue_is_configured()
    {
        var job = CreateJob(maxConcurrency: 1, maxQueueDepth: null);
        var queue = new JobQueueService();
        var started = 0;

        Assert.That(queue.Admit(job, Mock.Of<IJobTask>(), new CancellationTokenSource(), () => started++), Is.EqualTo(JobQueueAdmission.Started));

        var admission = queue.Admit(job, Mock.Of<IJobTask>(), new CancellationTokenSource(), () => started++);

        Assert.That(admission, Is.EqualTo(JobQueueAdmission.Skipped));
        Assert.That(started, Is.EqualTo(1));
        Assert.That(queue.ReadQueueLength(job), Is.EqualTo(0));
    }

    [Test]
    public void Admit_throws_invalid_operation_exception_for_job_without_concurrency_limit()
    {
        var job = CreateJob(maxConcurrency: null, maxQueueDepth: null);
        var queue = new JobQueueService();

        Assert.Throws<InvalidOperationException>(() => queue.Admit(
            job,
            Mock.Of<IJobTask>(),
            new CancellationTokenSource(),
            () => { }));
    }

    [Test]
    public void ReadQueuedTasks_returns_waiting_tasks_in_arrival_order()
    {
        var job = CreateJob(maxConcurrency: 1, maxQueueDepth: 0);
        var queue = new JobQueueService();
        var firstTask = Mock.Of<IJobTask>();
        var secondTask = Mock.Of<IJobTask>();

        queue.Admit(job, Mock.Of<IJobTask>(), new CancellationTokenSource(), () => { });
        queue.Admit(job, firstTask, new CancellationTokenSource(), () => { });
        queue.Admit(job, secondTask, new CancellationTokenSource(), () => { });

        Assert.That(queue.ReadQueuedTasks(job), Is.EqualTo(new[] { firstTask, secondTask }));
    }

    [Test]
    public void ReadQueuedTasks_returns_empty_collection_for_unknown_job()
    {
        var queue = new JobQueueService();

        Assert.That(queue.ReadQueuedTasks(CreateJob(maxConcurrency: 1, maxQueueDepth: 0)), Is.Empty);
    }

    [Test]
    public void ReadQueueLength_returns_zero_for_unknown_job()
    {
        var queue = new JobQueueService();

        Assert.That(queue.ReadQueueLength(CreateJob(maxConcurrency: 1, maxQueueDepth: 0)), Is.EqualTo(0));
    }

    [Test]
    public void ReadRunningCount_returns_zero_for_unknown_job()
    {
        var queue = new JobQueueService();

        Assert.That(queue.ReadRunningCount(CreateJob(maxConcurrency: 1, maxQueueDepth: 0)), Is.EqualTo(0));
    }

    private static Job CreateJob(int? maxConcurrency, int? maxQueueDepth)
    {
        return new Job("job-1", null, typeof(JobQueueServiceTests).GetMethod(nameof(Admit_starts_immediately_when_a_slot_is_free))!)
        {
            MaxConcurrency = maxConcurrency,
            MaxQueueDepth = maxQueueDepth
        };
    }
}
