using Invokable.Conditions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;

namespace Invokable.Service;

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
            executionPipelineService.Object);

        var result = service.Execute(job);

        Assert.That(result, Is.TypeOf<JobTask>());
        Assert.That(((JobTask)result).Job, Is.SameAs(job));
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
        var service = new JobTaskExecutionService(
            Mock.Of<ILogger<JobTaskExecutionService>>(),
            scopeFactory.Object,
            executionConditionService.Object,
            executionPipelineService);

        var result = (JobTask)service.Execute(job);

        Assert.That(result.Status.Status, Is.EqualTo(JobTaskStatusEnum.Skipped));
        Assert.That(result.Status.Message, Is.EqualTo("blocked"));
        executionConditionService.Verify(item => item.CheckExecutionConditionsAsync(It.IsAny<IJobExecutionContext>(), It.IsAny<CancellationToken>()), Times.Once);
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
            executionPipelineService.Object);

        var result = (JobTask)await service.ExecuteAsync(job);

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

    private static JobTaskExecutionService CreateService(IServiceScopeFactory? scopeFactoryOverride = null)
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
            executionConditionService.Object,
            executionPipelineService.Object);
    }

    private sealed class TestTarget
    {
        public bool WasCalled { get; private set; }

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

        public string RunWithDependencies(IJobExecutionContext context, TestDependency dependency, string? optionalValue)
        {
            WasCalled = true;
            ReceivedContext = context;
            Dependency = dependency;
            return optionalValue is null ? "dependency-result" : optionalValue;
        }

        public void RequiresMissingDependency(IMissingDependency dependency)
        {
            WasCalled = true;
        }

        public IJobExecutionContext? ReceivedContext { get; private set; }

        public TestDependency? Dependency { get; private set; }
    }

    private sealed class TestDependency
    {
    }

    private interface IMissingDependency
    {
    }
}