using Invokable.Conditions;
using Invokable.Configuration;
using Invokable.Observability;
using Invokable.Storages;
using Invokable.Storages.Records;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using System;
using System.Linq;

using Invokable.Service;
namespace Invokable.Test.Service;

public class JobTaskExecutionServiceTests
{
    [Test]
    public void Execute_returns_task_for_job()
    {
        var target = new TestTarget();
        var job = new Job("job-1", target, typeof(TestTarget).GetMethod(nameof(TestTarget.Run))!);
        var serviceProvider = new Mock<IServiceProvider>();
        var scope = new Mock<IServiceScope>();
        var scopeFactory = new Mock<IServiceScopeFactory>();
        var executionConditionService = new Mock<IJobExecutionConditionService>();
        executionConditionService
            .Setup(item => item.CheckExecutionConditionsAsync(It.IsAny<IJobExecutionContext>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Invokable.Conditions.ExecutionConditionResult.Ready);

        scope.SetupGet(item => item.ServiceProvider).Returns(serviceProvider.Object);
        scopeFactory.Setup(item => item.CreateScope()).Returns(scope.Object);
        var executionPipelineService = new Mock<IJobExecutionPipelineService>();
        executionPipelineService
            .Setup(item => item.ExecuteAsync(
                It.IsAny<IJobExecutionContext>(),
                It.IsAny<Invokable.Pipeline.AsyncExecutionDelegate>(),
                It.IsAny<CancellationToken>()))
            .Callback<IJobExecutionContext, Invokable.Pipeline.AsyncExecutionDelegate, CancellationToken>((_, terminal, _) => terminal().GetAwaiter().GetResult())
            .Returns(Task.CompletedTask);
        var service = new JobTaskExecutionService(
            Mock.Of<ILogger<JobTaskExecutionService>>(),
            scopeFactory.Object,
            executionConditionService.Object,
            executionPipelineService.Object,
            new JobTargetObjectCacheService(serviceProvider.Object),
            new JobQueueService(),
            CreateJournalService());

        var result = service.Execute(job);

        Assert.That(result, Is.TypeOf<JobTask>());
        Assert.That(((JobTask)result).Job, Is.SameAs(job));
        Assert.That(((JobTask)result).StartDate, Is.Not.Null);
        Assert.That(((JobTask)result).EndDate, Is.Not.Null);
        Assert.That(((JobTask)result).ExecutionDuration, Is.GreaterThanOrEqualTo(TimeSpan.Zero));
        Assert.That(((JobTask)result).TotalDuration, Is.GreaterThanOrEqualTo(TimeSpan.Zero));
        Assert.That(((JobTask)result).SignalDate, Is.LessThanOrEqualTo(((JobTask)result).StartDate!.Value));
        scopeFactory.Verify(item => item.CreateScope(), Times.Once);
    }

    [Test]
    public void Execute_skips_task_when_execution_conditions_are_not_met()
    {
        var target = new TestTarget();
        var job = new Job("job-1", target, typeof(TestTarget).GetMethod(nameof(TestTarget.Run))!);
        var serviceProvider = new Mock<IServiceProvider>();
        var scope = new Mock<IServiceScope>();
        var scopeFactory = new Mock<IServiceScopeFactory>();
        var executionConditionService = new Mock<IJobExecutionConditionService>();
        executionConditionService
            .Setup(item => item.CheckExecutionConditionsAsync(It.IsAny<IJobExecutionContext>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ExecutionConditionResult(ExecutionConditionStatus.NotReady, "blocked"));

        scope.SetupGet(item => item.ServiceProvider).Returns(serviceProvider.Object);
        scopeFactory.Setup(item => item.CreateScope()).Returns(scope.Object);
        var executionPipelineService = Mock.Of<IJobExecutionPipelineService>();
        var eventPublisher = new Mock<IInvokableEventPublisher>();
        var service = new JobTaskExecutionService(
            Mock.Of<ILogger<JobTaskExecutionService>>(),
            scopeFactory.Object,
            executionConditionService.Object,
            executionPipelineService,
            new JobTargetObjectCacheService(serviceProvider.Object),
            new JobQueueService(),
            CreateJournalService(eventPublisher.Object),
            null,
            eventPublisher.Object);

        var result = (JobTask)service.Execute(job);

        Assert.That(result.Status.Status, Is.EqualTo(JobTaskStatusEnum.Skipped));
        Assert.That(result.Status.Message, Is.EqualTo("blocked"));
        executionConditionService.Verify(item => item.CheckExecutionConditionsAsync(It.IsAny<IJobExecutionContext>(), It.IsAny<CancellationToken>()), Times.Once);
        eventPublisher.Verify(item => item.PublishAsync(
            It.Is<JobExecutionEvent>(executionEvent => executionEvent.Type == JobExecutionEventType.Skipped && executionEvent.Message == "blocked" && executionEvent.Context != null),
            It.IsAny<CancellationToken>()), Times.Once);
    }
    [Test]
    public void Execute_skips_a_disabled_job_without_evaluating_conditions()
    {
        var target = new TestTarget();
        var job = new Job("job-1", target, typeof(TestTarget).GetMethod(nameof(TestTarget.Run))!) { Enabled = false };
        var executionConditionService = new Mock<IJobExecutionConditionService>();
        executionConditionService
            .Setup(item => item.CheckExecutionConditionsAsync(It.IsAny<IJobExecutionContext>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ExecutionConditionResult(ExecutionConditionStatus.Ready, "ready"));
        var service = CreateService(executionConditionServiceOverride: executionConditionService.Object);

        var result = (JobTask)service.Execute(job);

        Assert.That(result.Status.Status, Is.EqualTo(JobTaskStatusEnum.Skipped));
        Assert.That(result.Status.Message, Does.Contain("disabled"));
        Assert.That(target.WasCalled, Is.False);
        executionConditionService.Verify(item => item.CheckExecutionConditionsAsync(It.IsAny<IJobExecutionContext>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task ExecuteAsync_uses_async_conditions_and_pipeline()
    {
        var target = new TestTarget();
        var job = new Job("job-1", target, typeof(TestTarget).GetMethod(nameof(TestTarget.RunAsync))!);
        var scope = new Mock<IServiceScope>();
        var scopeFactory = new Mock<IServiceScopeFactory>();
        var executionConditionService = new Mock<IJobExecutionConditionService>();
        executionConditionService
            .Setup(item => item.CheckExecutionConditionsAsync(It.IsAny<IJobExecutionContext>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Invokable.Conditions.ExecutionConditionResult.Ready);

        scope.SetupGet(item => item.ServiceProvider).Returns(Mock.Of<IServiceProvider>());
        scopeFactory.Setup(item => item.CreateScope()).Returns(scope.Object);
        var executionPipelineService = new Mock<IJobExecutionPipelineService>();
        executionPipelineService
            .Setup(item => item.ExecuteAsync(
                It.IsAny<IJobExecutionContext>(),
                It.IsAny<Invokable.Pipeline.AsyncExecutionDelegate>(),
                It.IsAny<CancellationToken>()))
            .Callback<IJobExecutionContext, Invokable.Pipeline.AsyncExecutionDelegate, CancellationToken>((_, terminal, _) => terminal().GetAwaiter().GetResult())
            .Returns(Task.CompletedTask);
        var service = new JobTaskExecutionService(
            Mock.Of<ILogger<JobTaskExecutionService>>(),
            scopeFactory.Object,
            executionConditionService.Object,
            executionPipelineService.Object,
            new JobTargetObjectCacheService(Mock.Of<IServiceProvider>()),
            new JobQueueService(),
            CreateJournalService());

        var result = (JobTask)await service.ExecuteAsync(job);
        await result.Task;

        Assert.That(result.Status.Status, Is.EqualTo(JobTaskStatusEnum.Completed));
        Assert.That(result.Result, Is.EqualTo("async-result"));
        executionConditionService.Verify(item => item.CheckExecutionConditionsAsync(It.IsAny<IJobExecutionContext>(), It.IsAny<CancellationToken>()), Times.Once);
        executionPipelineService.Verify(item => item.ExecuteAsync(
            It.IsAny<IJobExecutionContext>(),
            It.IsAny<Invokable.Pipeline.AsyncExecutionDelegate>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void Execute_invokes_synchronous_job_and_stores_result()
    {
        var target = new TestTarget();
        var job = new Job("job-1", target, typeof(TestTarget).GetMethod(nameof(TestTarget.RunWithResult))!);
        var service = CreateService();

        var result = (JobTask)service.Execute(job);

        Assert.That(result.Status.Status, Is.EqualTo(JobTaskStatusEnum.Completed));
        Assert.That(result.Result, Is.EqualTo("sync-result"));
        Assert.That(target.WasCalled, Is.True);
    }

    [Test]
    public void Execute_resolves_services_and_execution_context_parameters()
    {
        var target = new TestTarget();
        var dependency = new TestDependency();
        var job = new Job("job-1", target, typeof(TestTarget).GetMethod(nameof(TestTarget.RunWithDependencies))!);
        var scope = new Mock<IServiceScope>();
        var scopeFactory = new Mock<IServiceScopeFactory>();
        var serviceProvider = new Mock<IServiceProvider>();
        serviceProvider
            .Setup(item => item.GetService(typeof(TestDependency)))
            .Returns(dependency);
        scope.SetupGet(item => item.ServiceProvider).Returns(serviceProvider.Object);
        scopeFactory.Setup(item => item.CreateScope()).Returns(scope.Object);

        var service = CreateService(scopeFactory.Object);

        var result = (JobTask)service.Execute(job);

        Assert.That(result.Status.Status, Is.EqualTo(JobTaskStatusEnum.Completed));
        Assert.That(result.Result, Is.EqualTo("dependency-result"));
        Assert.That(target.ReceivedContext, Is.Not.Null);
        Assert.That(target.Dependency, Is.SameAs(dependency));
    }

    [Test]
    public void Execute_fails_before_invoking_job_when_non_nullable_parameter_cannot_be_resolved()
    {
        var target = new TestTarget();
        var job = new Job("job-1", target, typeof(TestTarget).GetMethod(nameof(TestTarget.RequiresMissingDependency))!);
        var service = CreateService();

        var result = (JobTask)service.Execute(job);

        Assert.That(result.Status.Status, Is.EqualTo(JobTaskStatusEnum.Failed));
        Assert.That(result.Status.Message, Does.Contain(nameof(IMissingDependency)));
        Assert.That(target.WasCalled, Is.False);
    }

    [Test]
    public void Execute_creates_a_new_target_object_for_each_scoped_execution()
    {
        var method = typeof(CacheTarget).GetMethod(nameof(CacheTarget.GetInstanceId))!;
        var job = new Job("job-1", null, method, TargetObjectLifetime.Scoped);
        var service = CreateService();

        var firstResult = (JobTask)service.Execute(job);
        var secondResult = (JobTask)service.Execute(job);

        Assert.That(firstResult.Result, Is.Not.EqualTo(secondResult.Result));
    }

    [Test]
    public void Execute_reuses_the_same_target_object_for_each_singleton_execution()
    {
        var method = typeof(CacheTarget).GetMethod(nameof(CacheTarget.GetInstanceId))!;
        var job = new Job("job-1", null, method, TargetObjectLifetime.Singleton);
        var service = CreateService();

        var firstResult = (JobTask)service.Execute(job);
        var secondResult = (JobTask)service.Execute(job);

        Assert.That(secondResult.Result, Is.EqualTo(firstResult.Result));
    }

    [Test]
    public void Execute_creates_target_object_with_constructor_dependencies_from_root_service_provider()
    {
        var dependency = new TestDependency();
        var rootServiceProvider = new Mock<IServiceProvider>();
        rootServiceProvider
            .Setup(item => item.GetService(typeof(TestDependency)))
            .Returns(dependency);
        var method = typeof(DependencyTarget).GetMethod(nameof(DependencyTarget.GetDependency))!;
        var job = new Job("job-1", null, method, TargetObjectLifetime.Singleton);
        var cache = new JobTargetObjectCacheService(rootServiceProvider.Object);
        var service = CreateService(targetObjectCacheService: cache);

        var result = (JobTask)service.Execute(job);

        Assert.That(result.Status.Status, Is.EqualTo(JobTaskStatusEnum.Completed));
        Assert.That(result.Result, Is.SameAs(dependency));
    }

    [Test]
    public void Execute_injects_the_job_feature_into_the_target_method()
    {
        var target = new TestTarget();
        var collection = new JobDescriptionCollection();
        var builder = collection.Add((Func<string, string>)(message => message));
        builder.Id("job-1").AddFeature(new FeatureOptions(5));
        var job = new Job("job-1", target, typeof(TestTarget).GetMethod(nameof(TestTarget.RunWithFeature))!);
        var scope = new Mock<IServiceScope>();
        var scopeFactory = new Mock<IServiceScopeFactory>();
        var serviceProvider = new Mock<IServiceProvider>();
        serviceProvider
            .Setup(item => item.GetService(typeof(JobDescriptionCollection)))
            .Returns(collection);
        scope.SetupGet(item => item.ServiceProvider).Returns(serviceProvider.Object);
        scopeFactory.Setup(item => item.CreateScope()).Returns(scope.Object);
        var service = CreateService(scopeFactory.Object);

        var result = (JobTask)service.Execute(job);

        Assert.That(result.Status.Status, Is.EqualTo(JobTaskStatusEnum.Completed));
        Assert.That(result.Result, Is.EqualTo("feature-5"));
        Assert.That(target.Feature, Is.Not.Null);
        Assert.That(target.Feature!.Feature!.MaxAttempts, Is.EqualTo(5));
    }

    [Test]
    public void Execute_injects_an_empty_feature_when_the_job_has_no_feature()
    {
        var target = new TestTarget();
        var collection = new JobDescriptionCollection();
        var builder = collection.Add((Func<string, string>)(message => message));
        builder.Id("job-1");
        var job = new Job("job-1", target, typeof(TestTarget).GetMethod(nameof(TestTarget.RunWithFeature))!);
        var scope = new Mock<IServiceScope>();
        var scopeFactory = new Mock<IServiceScopeFactory>();
        var serviceProvider = new Mock<IServiceProvider>();
        serviceProvider
            .Setup(item => item.GetService(typeof(JobDescriptionCollection)))
            .Returns(collection);
        scope.SetupGet(item => item.ServiceProvider).Returns(serviceProvider.Object);
        scopeFactory.Setup(item => item.CreateScope()).Returns(scope.Object);
        var service = CreateService(scopeFactory.Object);

        var result = (JobTask)service.Execute(job);

        Assert.That(result.Status.Status, Is.EqualTo(JobTaskStatusEnum.Completed));
        Assert.That(result.Result, Is.EqualTo("feature-none"));
        Assert.That(target.Feature, Is.Not.Null);
        Assert.That(target.Feature!.Feature, Is.Null);
    }

    [Test]
    public async Task ExecuteAsync_returns_cancelled_task_when_cancellation_is_requested_before_execution()
    {
        using var cancellationSource = new CancellationTokenSource();
        cancellationSource.Cancel();
        var service = CreateService();

        var result = (JobTask)await service.ExecuteAsync(
            new Job("job-1", new TestTarget(), typeof(TestTarget).GetMethod(nameof(TestTarget.Run))!),
            cancellationSource.Token);
        await result.Task;

        Assert.That(result.Status.Status, Is.EqualTo(JobTaskStatusEnum.Cancelled));
        Assert.That(result.Status.Message, Is.EqualTo("Job execution was cancelled."));
    }

    [Test]
    public async Task ExecuteAsync_returns_cancelled_task_when_application_is_stopping()
    {
        using var applicationStoppingSource = new CancellationTokenSource();
        var applicationLifetime = new Mock<IHostApplicationLifetime>();
        applicationLifetime.SetupGet(item => item.ApplicationStopping).Returns(applicationStoppingSource.Token);
        var service = CreateService(applicationLifetime: applicationLifetime.Object);
        applicationStoppingSource.Cancel();

        var result = (JobTask)await service.ExecuteAsync(
            new Job("job-1", new TestTarget(), typeof(TestTarget).GetMethod(nameof(TestTarget.Run))!));
        await result.Task;

        Assert.That(result.Status.Status, Is.EqualTo(JobTaskStatusEnum.Cancelled));
    }

    [Test]
    public async Task ExecuteAsync_propagates_caller_cancellation_into_the_target_method()
    {
        using var cancellationSource = new CancellationTokenSource();
        var target = new TestTarget();
        var pipeline = new Mock<IJobExecutionPipelineService>();
        pipeline
            .Setup(item => item.ExecuteAsync(
                It.IsAny<IJobExecutionContext>(),
                It.IsAny<Invokable.Pipeline.AsyncExecutionDelegate>(),
                It.IsAny<CancellationToken>()))
            .Returns<IJobExecutionContext, Invokable.Pipeline.AsyncExecutionDelegate, CancellationToken>((_, terminal, _) => terminal());
        var service = CreateService(executionPipelineServiceOverride: pipeline.Object);
        var job = new Job("job-1", target, typeof(TestTarget).GetMethod(nameof(TestTarget.RunUntilCancelled))!);

        var execution = service.ExecuteAsync(job, cancellationSource.Token);
        await target.Started.Task;

        cancellationSource.Cancel();
        var result = (JobTask)await execution;
        await result.Task;

        Assert.That(result.Status.Status, Is.EqualTo(JobTaskStatusEnum.Cancelled));
        Assert.That(result.CancellationToken.IsCancellationRequested, Is.True);
    }

    [Test]
    public async Task ExecuteAsync_cancels_running_job_when_application_is_stopping()
    {
        using var applicationStoppingSource = new CancellationTokenSource();
        var applicationLifetime = new Mock<IHostApplicationLifetime>();
        applicationLifetime.SetupGet(item => item.ApplicationStopping).Returns(applicationStoppingSource.Token);
        var target = new TestTarget();
        var pipeline = new Mock<IJobExecutionPipelineService>();
        pipeline
            .Setup(item => item.ExecuteAsync(
                It.IsAny<IJobExecutionContext>(),
                It.IsAny<Invokable.Pipeline.AsyncExecutionDelegate>(),
                It.IsAny<CancellationToken>()))
            .Returns<IJobExecutionContext, Invokable.Pipeline.AsyncExecutionDelegate, CancellationToken>((_, terminal, _) => terminal());
        var service = CreateService(
            executionPipelineServiceOverride: pipeline.Object,
            applicationLifetime: applicationLifetime.Object);
        var execution = service.ExecuteAsync(
            new Job("job-1", target, typeof(TestTarget).GetMethod(nameof(TestTarget.RunUntilCancelled))!));

        await target.Started.Task;
        applicationStoppingSource.Cancel();
        var result = (JobTask)await execution;
        await result.Task;

        Assert.That(result.Status.Status, Is.EqualTo(JobTaskStatusEnum.Cancelled));
    }

    [Test]
    public async Task ExecuteAsync_returns_job_task_immediately_and_completes_it_in_the_background()
    {
        var target = new TestTarget();
        var pipeline = new Mock<IJobExecutionPipelineService>();
        pipeline
            .Setup(item => item.ExecuteAsync(
                It.IsAny<IJobExecutionContext>(),
                It.IsAny<Invokable.Pipeline.AsyncExecutionDelegate>(),
                It.IsAny<CancellationToken>()))
            .Returns<IJobExecutionContext, Invokable.Pipeline.AsyncExecutionDelegate, CancellationToken>((_, terminal, _) => terminal());
        var service = CreateService(executionPipelineServiceOverride: pipeline.Object);
        var job = new Job("job-1", target, typeof(TestTarget).GetMethod(nameof(TestTarget.RunUntilReleased))!);

        var jobTask = await service.ExecuteAsync(job);

        await target.Started.Task;
        Assert.That(jobTask.Status.Status, Is.EqualTo(JobTaskStatusEnum.Running));
        Assert.That(jobTask.Task.IsCompleted, Is.False);

        target.Release.TrySetResult(true);
        await jobTask.Task;

        Assert.That(jobTask.Status.Status, Is.EqualTo(JobTaskStatusEnum.Completed));
        Assert.That(jobTask.Result, Is.EqualTo("released"));
    }

    [Test]
    public async Task ExecuteAsync_links_the_job_task_cancellation_token_with_the_execution()
    {
        using var cancellationSource = new CancellationTokenSource();
        var target = new TestTarget();
        var pipeline = new Mock<IJobExecutionPipelineService>();
        pipeline
            .Setup(item => item.ExecuteAsync(
                It.IsAny<IJobExecutionContext>(),
                It.IsAny<Invokable.Pipeline.AsyncExecutionDelegate>(),
                It.IsAny<CancellationToken>()))
            .Returns<IJobExecutionContext, Invokable.Pipeline.AsyncExecutionDelegate, CancellationToken>((_, terminal, _) => terminal());
        var service = CreateService(executionPipelineServiceOverride: pipeline.Object);
        var job = new Job("job-1", target, typeof(TestTarget).GetMethod(nameof(TestTarget.RunUntilCancelled))!);

        var jobTask = await service.ExecuteAsync(job, cancellationSource.Token);

        await target.Started.Task;
        Assert.That(jobTask.CancellationToken.CanBeCanceled, Is.True);

        cancellationSource.Cancel();

        Assert.That(jobTask.CancellationToken.IsCancellationRequested, Is.True);
        await jobTask.Task;

        Assert.That(jobTask.Status.Status, Is.EqualTo(JobTaskStatusEnum.Cancelled));
    }

    [Test]
    public async Task ExecuteAsync_queues_executions_when_concurrency_limit_is_reached()
    {
        var target = new TestTarget();
        var pipeline = new Mock<IJobExecutionPipelineService>();
        pipeline
            .Setup(item => item.ExecuteAsync(
                It.IsAny<IJobExecutionContext>(),
                It.IsAny<Invokable.Pipeline.AsyncExecutionDelegate>(),
                It.IsAny<CancellationToken>()))
            .Returns<IJobExecutionContext, Invokable.Pipeline.AsyncExecutionDelegate, CancellationToken>((_, terminal, _) => terminal());
        var service = CreateService(executionPipelineServiceOverride: pipeline.Object);
        var job = new Job("job-1", target, typeof(TestTarget).GetMethod(nameof(TestTarget.RunUntilReleased))!)
        {
            MaxConcurrency = 1,
            MaxQueueDepth = 0
        };

        var first = await service.ExecuteAsync(job);
        await target.Started.Task;
        var second = await service.ExecuteAsync(job);

        Assert.That(first.Status.Status, Is.EqualTo(JobTaskStatusEnum.Running));
        Assert.That(second.Status.Status, Is.EqualTo(JobTaskStatusEnum.Pending));
        Assert.That(second.StartDate, Is.Null);

        target.Release.TrySetResult(true);
        await first.Task;
        await second.Task;

        Assert.That(first.Status.Status, Is.EqualTo(JobTaskStatusEnum.Completed));
        Assert.That(second.Status.Status, Is.EqualTo(JobTaskStatusEnum.Completed));
        Assert.That(second.StartDate, Is.Not.Null);
        Assert.That(second.StartDate, Is.GreaterThanOrEqualTo(first.EndDate!.Value));
    }

    [Test]
    public async Task ExecuteAsync_skips_execution_when_concurrency_limit_is_reached_without_queue()
    {
        var target = new TestTarget();
        var pipeline = new Mock<IJobExecutionPipelineService>();
        pipeline
            .Setup(item => item.ExecuteAsync(
                It.IsAny<IJobExecutionContext>(),
                It.IsAny<Invokable.Pipeline.AsyncExecutionDelegate>(),
                It.IsAny<CancellationToken>()))
            .Returns<IJobExecutionContext, Invokable.Pipeline.AsyncExecutionDelegate, CancellationToken>((_, terminal, _) => terminal());
        var eventPublisher = new Mock<IInvokableEventPublisher>();
        var service = CreateService(executionPipelineServiceOverride: pipeline.Object, eventPublisher: eventPublisher.Object);
        var job = new Job("job-1", target, typeof(TestTarget).GetMethod(nameof(TestTarget.RunUntilReleased))!)
        {
            MaxConcurrency = 1
        };

        var first = await service.ExecuteAsync(job);
        await target.Started.Task;
        var second = await service.ExecuteAsync(job);

        Assert.That(second.Status.Status, Is.EqualTo(JobTaskStatusEnum.Skipped));
        Assert.That(second.Status.Message, Does.Contain("concurrency limit"));
        Assert.That(second.StartDate, Is.Null);
        Assert.That(second.EndDate, Is.Not.Null);
        Assert.That(second.Task.IsCompleted, Is.True);

        target.Release.TrySetResult(true);
        await first.Task;

        Assert.That(first.Status.Status, Is.EqualTo(JobTaskStatusEnum.Completed));

        await VerifyEventPublishedAsync(eventPublisher, executionEvent =>
            executionEvent.Type == JobExecutionEventType.Skipped && executionEvent.JobTask == second && executionEvent.Context == null);
    }

    [Test]
    public async Task ExecuteAsync_records_journal_entries_through_the_journal_service()
    {
        var eventPublisher = new Mock<IInvokableEventPublisher>();
        var journalService = CreateJournalService(eventPublisher.Object);
        var service = CreateService(eventPublisher: eventPublisher.Object, journalService: journalService);
        var job = new Job("job-1", new TestTarget(), typeof(TestTarget).GetMethod(nameof(TestTarget.Run))!);

        var result = await service.ExecuteAsync(job);
        await result.Task;

        Assert.That((await journalService.ReadEntriesAsync(result.JobTaskId)).Select(entry => entry.Message), Does.Contain("Job execution started."));

        await VerifyJournalEventPublishedAsync(eventPublisher, journalEvent =>
            journalEvent.JobTask == result && journalEvent.Entry.Message == "Job execution started.");
    }

    [Test]
    public async Task ExecuteAsync_marks_job_timed_out_when_the_timeout_elapses()
    {
        var eventPublisher = new Mock<IInvokableEventPublisher>();
        var target = new TestTarget();
        var pipeline = new Mock<IJobExecutionPipelineService>();
        pipeline
            .Setup(item => item.ExecuteAsync(
                It.IsAny<IJobExecutionContext>(),
                It.IsAny<Invokable.Pipeline.AsyncExecutionDelegate>(),
                It.IsAny<CancellationToken>()))
            .Returns<IJobExecutionContext, Invokable.Pipeline.AsyncExecutionDelegate, CancellationToken>((_, terminal, _) => terminal());
        var service = CreateService(executionPipelineServiceOverride: pipeline.Object, eventPublisher: eventPublisher.Object);
        var job = new Job("job-1", target, typeof(TestTarget).GetMethod(nameof(TestTarget.RunUntilCancelled))!)
        {
            Timeout = TimeSpan.FromMilliseconds(50)
        };

        var jobTask = await service.ExecuteAsync(job);
        await jobTask.Task;

        Assert.That(jobTask.Status.Status, Is.EqualTo(JobTaskStatusEnum.TimedOut));
        Assert.That(jobTask.Status.Message, Does.Contain("timed out"));
        Assert.That(jobTask.EndDate, Is.Not.Null);
        eventPublisher.Verify(item => item.PublishAsync(
            It.Is<JobExecutionEvent>(executionEvent => executionEvent.Type == JobExecutionEventType.TimedOut),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task ExecuteAsync_marks_synchronous_job_timed_out_while_its_thread_is_still_running()
    {
        var target = new TestTarget();
        var service = CreateService();
        var job = new Job("job-1", target, typeof(TestTarget).GetMethod(nameof(TestTarget.RunBlocked))!)
        {
            Timeout = TimeSpan.FromMilliseconds(50)
        };

        var jobTask = await service.ExecuteAsync(job);
        await jobTask.Task;

        Assert.That(jobTask.Status.Status, Is.EqualTo(JobTaskStatusEnum.TimedOut));
        Assert.That(jobTask.StartDate, Is.Not.Null);
        Assert.That(jobTask.EndDate, Is.Not.Null);
    }

    [Test]
    public void Execute_preserves_the_stack_trace_of_synchronous_exceptions()
    {
        var customLogger = new CapturingLogger();
        var job = new Job("job-1", new TestTarget(), typeof(TestTarget).GetMethod(nameof(TestTarget.ThrowSynchronously))!)
        {
            LoggerKind = JobLoggerKind.Custom,
            Logger = customLogger
        };

        CreateService().Execute(job);

        var exception = customLogger.Exceptions.FirstOrDefault(item => item is not null);

        Assert.That(exception, Is.Not.Null);
        Assert.That(exception!.StackTrace, Does.Contain(nameof(TestTarget.ThrowSynchronously)));
    }

    [Test]
    public async Task ExecuteAsync_records_start_and_end_in_the_journal()
    {
        var job = new Job("job-1", new TestTarget(), typeof(TestTarget).GetMethod(nameof(TestTarget.Run))!);
        var journalService = CreateJournalService();
        var service = CreateService(journalService: journalService);

        var jobTask = await service.ExecuteAsync(job);
        await jobTask.Task;

        var entries = await journalService.ReadEntriesAsync(jobTask.JobTaskId);
        Assert.That(entries, Has.Count.EqualTo(2));
        Assert.That(entries[0].Message, Is.EqualTo("Job execution started."));
        Assert.That(entries[^1].Message, Does.Contain("Job execution ended with status"));
        Assert.That(entries[^1].Message, Does.Contain("Completed"));
    }

    [Test]
    public async Task ExecuteAsync_forwards_entries_to_a_custom_logger()
    {
        var customLogger = new CapturingLogger();
        var job = new Job("job-1", new TestTarget(), typeof(TestTarget).GetMethod(nameof(TestTarget.Run))!)
        {
            LoggerKind = JobLoggerKind.Custom,
            Logger = customLogger
        };
        var service = CreateService();

        var jobTask = await service.ExecuteAsync(job);
        await jobTask.Task;

        Assert.That(customLogger.Messages, Has.Some.Contains("Job execution started."));
        Assert.That(customLogger.Messages, Has.Some.Contains("Job execution ended with status"));
    }

    [Test]
    public async Task ExecuteAsync_logs_into_the_journal_only_when_application_logging_is_not_configured()
    {
        var job = new Job("job-1", new TestTarget(), typeof(TestTarget).GetMethod(nameof(TestTarget.Run))!)
        {
            LoggerKind = JobLoggerKind.Application
        };
        var journalService = CreateJournalService();
        var service = CreateService(journalService: journalService);

        var jobTask = await service.ExecuteAsync(job);
        await jobTask.Task;

        Assert.That(jobTask.Status.Status, Is.EqualTo(JobTaskStatusEnum.Completed));
        Assert.That(await journalService.ReadEntriesAsync(jobTask.JobTaskId), Is.Not.Empty);
    }

    [Test]
    public async Task ExecuteAsync_injects_the_job_logger_into_the_target_method()
    {
        var customLogger = new CapturingLogger();
        var target = new TestTarget();
        var job = new Job("job-1", target, typeof(TestTarget).GetMethod(nameof(TestTarget.RunWithLogger))!)
        {
            LoggerKind = JobLoggerKind.Custom,
            Logger = customLogger
        };
        var journalService = CreateJournalService();
        var service = CreateService(journalService: journalService);

        var jobTask = await service.ExecuteAsync(job);
        await jobTask.Task;

        Assert.That(target.ReceivedLogger, Is.Not.Null);
        Assert.That(customLogger.Messages, Has.Some.Contains("logged by the job"));
        Assert.That(await journalService.ReadEntriesAsync(jobTask.JobTaskId), Has.Some.Matches<JobTaskJournalEntry>(entry => entry!.Message == "logged by the job"));
    }

    [Test]
    public async Task ExecuteAsync_carries_the_state_of_the_running_execution()
    {
        var target = new TestTarget();
        var pipeline = new Mock<IJobExecutionPipelineService>();
        pipeline
            .Setup(item => item.ExecuteAsync(
                It.IsAny<IJobExecutionContext>(),
                It.IsAny<Invokable.Pipeline.AsyncExecutionDelegate>(),
                It.IsAny<CancellationToken>()))
            .Returns<IJobExecutionContext, Invokable.Pipeline.AsyncExecutionDelegate, CancellationToken>((_, terminal, _) => terminal());
        var service = CreateService(executionPipelineServiceOverride: pipeline.Object);
        var job = new Job("job-1", target, typeof(TestTarget).GetMethod(nameof(TestTarget.RunUntilReleasedWithContext))!);

        var jobTask = await service.ExecuteAsync(job);
        await target.Started.Task;

        Assert.That(jobTask.State, Is.EqualTo("processing"));

        target.Release.TrySetResult(true);
        await jobTask.Task;

        Assert.That(jobTask.State, Is.EqualTo("processing"));
    }

    private sealed class CapturingLogger : ILogger
    {
        public List<string> Messages { get; } = new();

        public List<Exception?> Exceptions { get; } = new();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            Messages.Add(formatter(state, exception));
            Exceptions.Add(exception);
        }
    }

    [Test]
    public async Task ExecuteAsync_publishes_job_lifecycle_events()
    {
        var eventPublisher = new Mock<IInvokableEventPublisher>();
        var service = CreateService(eventPublisher: eventPublisher.Object);
        var job = new Job("job-1", new TestTarget(), typeof(TestTarget).GetMethod(nameof(TestTarget.Run))!);

        var result = await service.ExecuteAsync(job);
        await result.Task;

        Assert.That(result.Status.Status, Is.EqualTo(JobTaskStatusEnum.Completed));
        eventPublisher.Verify(item => item.PublishAsync(
            It.Is<JobExecutionEvent>(executionEvent => executionEvent.Type == JobExecutionEventType.Started && ReferenceEquals(executionEvent.Job, job)),
            It.IsAny<CancellationToken>()), Times.Once);
        eventPublisher.Verify(item => item.PublishAsync(
            It.Is<JobExecutionEvent>(executionEvent => executionEvent.Type == JobExecutionEventType.Completed && ReferenceEquals(executionEvent.Job, job)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void Execute_stores_result_from_value_task()
    {
        var job = new Job("job-1", new TestTarget(), typeof(TestTarget).GetMethod(nameof(TestTarget.RunValueTaskWithResult))!);

        var result = (JobTask)CreateService().Execute(job);

        Assert.That(result.Status.Status, Is.EqualTo(JobTaskStatusEnum.Completed));
        Assert.That(result.Result, Is.EqualTo("value-task-result"));
    }

    [Test]
    public async Task ExecuteAsync_resolves_arguments_by_parameter_name()
    {
        var job = new Job("job-1", new TestTarget(), typeof(TestTarget).GetMethod(nameof(TestTarget.RunWithArgument))!);
        var service = CreateService();

        var jobTask = await service.ExecuteAsync(job, arguments: new Dictionary<string, object?> { ["message"] = "hello" });
        await jobTask.Task;

        Assert.That(jobTask.Status.Status, Is.EqualTo(JobTaskStatusEnum.Completed));
        Assert.That(jobTask.Result, Is.EqualTo("hello"));
        Assert.That(jobTask.Arguments["message"], Is.EqualTo("hello"));
    }

    [Test]
    public async Task ExecuteAsync_uses_default_arguments_from_the_job()
    {
        var job = new Job("job-1", new TestTarget(), typeof(TestTarget).GetMethod(nameof(TestTarget.RunWithTwoParameters))!)
        {
            DefaultArguments = new Dictionary<string, object?> { ["greeting"] = "hi", ["count"] = 7 }
        };
        var service = CreateService();

        var jobTask = await service.ExecuteAsync(job);
        await jobTask.Task;

        Assert.That(jobTask.Status.Status, Is.EqualTo(JobTaskStatusEnum.Completed));
        Assert.That(jobTask.Result, Is.EqualTo("hi-7"));
        Assert.That(jobTask.Arguments["greeting"], Is.EqualTo("hi"));
        Assert.That(jobTask.Arguments["count"], Is.EqualTo(7));
    }

    [Test]
    public async Task ExecuteAsync_overrides_default_arguments_with_explicit_arguments()
    {
        var job = new Job("job-1", new TestTarget(), typeof(TestTarget).GetMethod(nameof(TestTarget.RunWithTwoParameters))!)
        {
            DefaultArguments = new Dictionary<string, object?> { ["greeting"] = "hi", ["count"] = 7 }
        };
        var service = CreateService();

        var jobTask = await service.ExecuteAsync(job, arguments: new Dictionary<string, object?> { ["count"] = 42 });
        await jobTask.Task;

        Assert.That(jobTask.Result, Is.EqualTo("hi-42"));
        Assert.That(jobTask.Arguments["greeting"], Is.EqualTo("hi"));
        Assert.That(jobTask.Arguments["count"], Is.EqualTo(42));
    }

    [Test]
    public async Task ExecuteAsync_rejects_unknown_argument_names_before_creating_the_job_task()
    {
        var job = new Job("job-1", new TestTarget(), typeof(TestTarget).GetMethod(nameof(TestTarget.Run))!);
        var service = CreateService();

        var exception = await Assert.ThrowsAsync<JobArgumentMismatchException>(() => service.ExecuteAsync(
            job,
            arguments: new Dictionary<string, object?> { ["message"] = "hello" }));

        Assert.That(exception.ArgumentName, Is.EqualTo("message"));
    }

    [Test]
    public async Task ExecuteAsync_marks_job_failed_when_argument_type_does_not_match()
    {
        var job = new Job("job-1", new TestTarget(), typeof(TestTarget).GetMethod(nameof(TestTarget.RunWithArgument))!);
        var service = CreateService();

        var jobTask = await service.ExecuteAsync(job, arguments: new Dictionary<string, object?> { ["message"] = 42 });
        await jobTask.Task;

        Assert.That(jobTask.Status.Status, Is.EqualTo(JobTaskStatusEnum.Failed));
        Assert.That(jobTask.Status.Message, Does.Contain("not assignable"));
    }

    [Test]
    public void Execute_completes_value_task_without_result()
    {
        var job = new Job("job-1", new TestTarget(), typeof(TestTarget).GetMethod(nameof(TestTarget.RunValueTask))!);

        var result = (JobTask)CreateService().Execute(job);

        Assert.That(result.Status.Status, Is.EqualTo(JobTaskStatusEnum.Completed));
        Assert.That(result.Result, Is.Null);
    }

    [Test]
    public async Task Execute_marks_job_failed_when_target_method_throws_synchronously()
    {
        var job = new Job("job-1", new TestTarget(), typeof(TestTarget).GetMethod(nameof(TestTarget.ThrowSynchronously))!);
        var journalService = CreateJournalService();
        var service = CreateService(journalService: journalService);

        var result = (JobTask)service.Execute(job);

        Assert.That(result.Status.Status, Is.EqualTo(JobTaskStatusEnum.Failed));
        Assert.That(result.Status.Message, Does.Contain("synchronous failure"));
        Assert.That(await journalService.ReadEntriesAsync(result.JobTaskId), Has.Some.Matches<JobTaskJournalEntry>(entry =>
            entry!.Level == LogLevel.Error && entry!.Message.Contains("synchronous failure")));

        var failedEntry = (await journalService.ReadEntriesAsync(result.JobTaskId)).Single(entry => entry.Level == LogLevel.Error && entry.Message.Contains("synchronous failure"));
        Assert.That(failedEntry.StackTrace, Is.Not.Null);
        Assert.That(failedEntry.StackTrace, Does.Contain("ThrowSynchronously"));
    }

    [Test]
    public async Task ExecuteAsync_marks_job_failed_when_target_method_throws_asynchronously()
    {
        var job = new Job("job-1", new TestTarget(), typeof(TestTarget).GetMethod(nameof(TestTarget.ThrowAsynchronously))!);

        var result = (JobTask)await CreateService().ExecuteAsync(job);
        await result.Task;

        Assert.That(result.Status.Status, Is.EqualTo(JobTaskStatusEnum.Failed));
        Assert.That(result.Status.Message, Does.Contain("asynchronous failure"));
    }

    [Test]
    public async Task ExecuteAsync_returns_cancelled_task_when_condition_is_cancelled()
    {
        using var cancellationSource = new CancellationTokenSource();
        var conditionService = new Mock<IJobExecutionConditionService>();
        conditionService
            .Setup(item => item.CheckExecutionConditionsAsync(It.IsAny<IJobExecutionContext>(), It.IsAny<CancellationToken>()))
            .Callback(() => cancellationSource.Cancel())
            .ThrowsAsync(new OperationCanceledException(cancellationSource.Token));
        var service = CreateService(executionConditionServiceOverride: conditionService.Object);
        var job = new Job("job-1", new TestTarget(), typeof(TestTarget).GetMethod(nameof(TestTarget.Run))!);

        var result = (JobTask)await service.ExecuteAsync(job, cancellationSource.Token);
        await result.Task;

        Assert.That(result.Status.Status, Is.EqualTo(JobTaskStatusEnum.Cancelled));
    }

    [Test]
    public void Execute_marks_job_failed_when_async_target_disposal_throws()
    {
        var method = typeof(AsyncDisposingTarget).GetMethod(nameof(AsyncDisposingTarget.Run))!;
        var job = new Job("job-1", null, method);

        var result = (JobTask)CreateService().Execute(job);

        Assert.That(result.Status.Status, Is.EqualTo(JobTaskStatusEnum.Failed));
        Assert.That(result.Status.Message, Does.Contain("disposal failure"));
    }

    private static JobTaskExecutionService CreateService(IServiceScopeFactory? scopeFactoryOverride = null, IJobTargetObjectCacheService? targetObjectCacheService = null, IHostApplicationLifetime? applicationLifetime = null, IJobExecutionPipelineService? executionPipelineServiceOverride = null, IInvokableEventPublisher? eventPublisher = null, IJobExecutionConditionService? executionConditionServiceOverride = null, IJobTaskJournalService? journalService = null, IJobTaskStore? taskStore = null)
    {
        var scope = new Mock<IServiceScope>();
        var scopeFactory = new Mock<IServiceScopeFactory>();
        scope.SetupGet(item => item.ServiceProvider).Returns(Mock.Of<IServiceProvider>());
        scopeFactory.Setup(item => item.CreateScope()).Returns(scope.Object);

        var executionConditionService = new Mock<IJobExecutionConditionService>();
        executionConditionService
            .Setup(item => item.CheckExecutionConditionsAsync(It.IsAny<IJobExecutionContext>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Invokable.Conditions.ExecutionConditionResult.Ready);

        var executionPipelineService = new Mock<IJobExecutionPipelineService>();
        executionPipelineService
            .Setup(item => item.ExecuteAsync(
                It.IsAny<IJobExecutionContext>(),
                It.IsAny<Invokable.Pipeline.AsyncExecutionDelegate>(),
                It.IsAny<CancellationToken>()))
            .Callback<IJobExecutionContext, Invokable.Pipeline.AsyncExecutionDelegate, CancellationToken>((_, terminal, _) => terminal().GetAwaiter().GetResult())
            .Returns(Task.CompletedTask);

        return new JobTaskExecutionService(
            Mock.Of<ILogger<JobTaskExecutionService>>(),
            scopeFactoryOverride ?? scopeFactory.Object,
            executionConditionServiceOverride ?? executionConditionService.Object,
            executionPipelineServiceOverride ?? executionPipelineService.Object,
            targetObjectCacheService ?? new JobTargetObjectCacheService(Mock.Of<IServiceProvider>()),
            new JobQueueService(),
            journalService ?? CreateJournalService(),
            applicationLifetime,
            eventPublisher,
            taskStore);
    }

    [Test]
    public async Task ExecuteAsync_persists_the_task_at_lifecycle_transitions()
    {
        var records = new List<JobTaskRecord>();
        var taskStore = new Mock<IJobTaskStore>();
        taskStore
            .Setup(item => item.UpsertAsync(It.IsAny<JobTaskRecord>(), It.IsAny<CancellationToken>()))
            .Callback<JobTaskRecord, CancellationToken>((record, _) => records.Add(record))
            .Returns(Task.CompletedTask);
        var service = CreateService(taskStore: taskStore.Object);
        var job = new Job("job-1", new TestTarget(), typeof(TestTarget).GetMethod(nameof(TestTarget.Run))!);

        var result = await service.ExecuteAsync(job);
        await result.Task;

        Assert.That(records, Is.Not.Empty);
        Assert.That(records[0].Status, Is.EqualTo(JobTaskStatusEnum.Pending), "The task is persisted as soon as it is created.");
        Assert.That(records.Select(record => record.Status), Does.Contain(JobTaskStatusEnum.Running));
        Assert.That(records[^1].Status, Is.EqualTo(JobTaskStatusEnum.Completed));
        Assert.That(records.All(record => record.JobId == "job-1"), Is.True);
        Assert.That(records.All(record => record.JobTaskId == result.JobTaskId), Is.True);
    }

    private static JobTaskJournalService CreateJournalService(IInvokableEventPublisher? eventPublisher = null)
    {
        return new JobTaskJournalService(NullLogger<JobTaskJournalService>.Instance, eventPublisher);
    }

    private static async Task VerifyEventPublishedAsync(Mock<IInvokableEventPublisher> eventPublisher, Func<JobExecutionEvent, bool> matches)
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

    private static async Task VerifyJournalEventPublishedAsync(Mock<IInvokableEventPublisher> eventPublisher, Func<JobTaskJournalEvent, bool> matches)
    {
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (true)
        {
            try
            {
                eventPublisher.Verify(item => item.PublishAsync(It.Is<JobTaskJournalEvent>(journalEvent => matches(journalEvent)), It.IsAny<CancellationToken>()), Times.Once);
                return;
            }
            catch (MockException) when (DateTime.UtcNow < deadline)
            {
                await Task.Delay(20);
            }
        }
    }

    private sealed class DependencyTarget
    {
        private readonly TestDependency dependency;

        public DependencyTarget(TestDependency dependency)
        {
            this.dependency = dependency;
        }

        public TestDependency GetDependency()
        {
            return dependency;
        }
    }

    private sealed class TestTarget
    {
        public bool WasCalled { get; private set; }
        public CancellationToken ReceivedCancellationToken { get; private set; }

        public void Run()
        {
            WasCalled = true;
        }

        public string RunWithResult()
        {
            WasCalled = true;
            return "sync-result";
        }

        public Task<string> RunAsync()
        {
            WasCalled = true;
            return Task.FromResult("async-result");
        }

        public ValueTask RunValueTask() => ValueTask.CompletedTask;

        public ValueTask<string> RunValueTaskWithResult() => ValueTask.FromResult("value-task-result");

        public string ThrowSynchronously() => throw new InvalidOperationException("synchronous failure");

        public Task ThrowAsynchronously() => Task.FromException(new InvalidOperationException("asynchronous failure"));

        public async Task RunUntilCancelled(CancellationToken cancellationToken)
        {
            Started.TrySetResult(true);
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        }

        public async Task<string> RunUntilReleased()
        {
            Started.TrySetResult(true);
            await Release.Task;
            return "released";
        }

        public void RunBlocked(CancellationToken cancellationToken)
        {
            // Deliberately ignores the token to document the synchronous orphan behaviour.
            Thread.Sleep(5000);
        }

        public ILogger? ReceivedLogger { get; private set; }

        public void RunWithLogger(ILogger logger)
        {
            ReceivedLogger = logger;
            logger.LogInformation("logged by the job");
        }

        public async Task RunUntilReleasedWithContext(IJobExecutionContext context)
        {
            context.State = "processing";
            Started.TrySetResult(true);
            await Release.Task;
        }

        public TaskCompletionSource<bool> Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void CaptureCancellationToken(CancellationToken cancellationToken)
        {
            ReceivedCancellationToken = cancellationToken;
        }

        public string RunWithDependencies(IJobExecutionContext context, TestDependency dependency, string? optionalValue)
        {
            WasCalled = true;
            ReceivedContext = context;
            Dependency = dependency;
            return optionalValue is null ? "dependency-result" : optionalValue;
        }

        public string RunWithArgument(string message) => message;

        public string RunWithTwoParameters(string greeting, int count) => $"{greeting}-{count}";

        public IFeature<FeatureOptions>? Feature { get; private set; }

        public string RunWithFeature(IFeature<FeatureOptions> feature)
        {
            WasCalled = true;
            Feature = feature;
            return feature.Feature is { } options ? $"feature-{options.MaxAttempts}" : "feature-none";
        }

        public void RequiresMissingDependency(IMissingDependency dependency)
        {
            WasCalled = true;
        }

        public IJobExecutionContext? ReceivedContext { get; private set; }

        public TestDependency? Dependency { get; private set; }

        public TaskCompletionSource<bool> Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private sealed class TestDependency
    {
    }

    private sealed class CacheTarget
    {
        private static int nextInstanceId;
        private readonly int instanceId = Interlocked.Increment(ref nextInstanceId);

        public int GetInstanceId()
        {
            return instanceId;
        }
    }

    private interface IMissingDependency
    {
    }

    private sealed class AsyncDisposingTarget : IAsyncDisposable
    {
        public void Run()
        {
        }

        public ValueTask DisposeAsync() => ValueTask.FromException(new InvalidOperationException("disposal failure"));
    }

    private sealed record FeatureOptions(int MaxAttempts);
}