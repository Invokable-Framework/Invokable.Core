using Invokable.Conditions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;

namespace Invokable.Service;

public class JobTaskExecutionServiceTests
{
    [Test]
    public void Execute_returns_task_for_job_and_initializes_execution_context()
    {
        var contextAccessor = new JobExecutionContextAccessor();

        var job = Mock.Of<IJob>();
        var serviceProvider = new Mock<IServiceProvider>();
        var scope = new Mock<IServiceScope>();
        var scopeFactory = new Mock<IServiceScopeFactory>();
        var executionConditionService = new Mock<IJobExecutionConditionService>();
        executionConditionService
            .Setup(item => item.CheckExecutionConditions(It.IsAny<IJobExecutionContext>()))
            .Returns(Invokable.Conditions.ExecutionConditionResult.Ready);

        serviceProvider.Setup(item => item.GetService(typeof(JobExecutionContextAccessor))).Returns(contextAccessor);
        scope.SetupGet(item => item.ServiceProvider).Returns(serviceProvider.Object);
        scopeFactory.Setup(item => item.CreateScope()).Returns(scope.Object);
        var service = new JobTaskExecutionService(
            Mock.Of<ILogger<JobTaskExecutionService>>(),
            scopeFactory.Object,
            executionConditionService.Object);

        var result = service.Execute(job);

        Assert.That(result, Is.TypeOf<JobTask>());
        Assert.That(((JobTask)result).Job, Is.SameAs(job));
        Assert.That(contextAccessor.Current, Is.TypeOf<JobExecutionContext>());
        Assert.That(((JobExecutionContext)contextAccessor.Current!).JobTask, Is.SameAs(result));
        scopeFactory.Verify(item => item.CreateScope(), Times.Once);
    }

    [Test]
    public void Execute_skips_task_when_execution_conditions_are_not_met()
    {
        var contextAccessor = new JobExecutionContextAccessor();
        var job = Mock.Of<IJob>();
        var serviceProvider = new Mock<IServiceProvider>();
        var scope = new Mock<IServiceScope>();
        var scopeFactory = new Mock<IServiceScopeFactory>();
        var executionConditionService = new Mock<IJobExecutionConditionService>();
        executionConditionService
            .Setup(item => item.CheckExecutionConditions(It.IsAny<IJobExecutionContext>()))
            .Returns(new ExecutionConditionResult(ExecutionConditionStatus.NotReady, "blocked"));

        serviceProvider.Setup(item => item.GetService(typeof(JobExecutionContextAccessor))).Returns(contextAccessor);
        scope.SetupGet(item => item.ServiceProvider).Returns(serviceProvider.Object);
        scopeFactory.Setup(item => item.CreateScope()).Returns(scope.Object);
        var service = new JobTaskExecutionService(
            Mock.Of<ILogger<JobTaskExecutionService>>(),
            scopeFactory.Object,
            executionConditionService.Object);

        var result = (JobTask)service.Execute(job);

        Assert.That(result.Status.Status, Is.EqualTo(JobTaskStatusEnum.Skipped));
        Assert.That(result.Status.Message, Is.EqualTo("blocked"));
        executionConditionService.Verify(item => item.CheckExecutionConditions(It.IsAny<IJobExecutionContext>()), Times.Once);
    }
}