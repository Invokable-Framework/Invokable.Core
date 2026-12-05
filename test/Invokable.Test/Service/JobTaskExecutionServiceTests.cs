using Invokable.Service;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;

namespace Invokable.Tests.Service;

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

        serviceProvider.Setup(item => item.GetService(typeof(JobExecutionContextAccessor))).Returns(contextAccessor);
        scope.SetupGet(item => item.ServiceProvider).Returns(serviceProvider.Object);
        scopeFactory.Setup(item => item.CreateScope()).Returns(scope.Object);
        var service = new JobTaskExecutionService(Mock.Of<ILogger<JobTaskExecutionService>>(), scopeFactory.Object);

        var result = service.Execute(job);

        Assert.That(result, Is.TypeOf<JobTask>());
        Assert.That(((JobTask)result).Job, Is.SameAs(job));
        Assert.That(contextAccessor.Current, Is.TypeOf<JobExecutionContext>());
        Assert.That(((JobExecutionContext)contextAccessor.Current!).JobTask, Is.SameAs(result));
        scopeFactory.Verify(item => item.CreateScope(), Times.Once);
    }
}