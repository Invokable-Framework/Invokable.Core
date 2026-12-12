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
        var job = Mock.Of<IJob>();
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
        var job = Mock.Of<IJob>();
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
        var job = Mock.Of<IJob>();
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
        executionConditionService.Verify(item => item.CheckExecutionConditionsAsync(It.IsAny<IJobExecutionContext>(), It.IsAny<CancellationToken>()), Times.Once);
        executionPipelineService.Verify(item => item.ExecuteAsync(
            It.IsAny<IJobExecutionContext>(),
            It.IsAny<Invokable.Pipeline.AsyncExecutionDelegate>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}