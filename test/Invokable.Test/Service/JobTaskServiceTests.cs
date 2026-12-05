using Invokable.Service;
using Microsoft.Extensions.Logging;
using Moq;

namespace Invokable.Tests.Service;

public class JobTaskServiceTests
{
    [Test]
    public void Execute_delegates_to_execution_service()
    {
        var job = Mock.Of<IJob>();
        var expectedTask = Mock.Of<IJobTask>();

        var executionService = new Mock<IJobTaskExecutionService>();
        executionService.Setup(item => item.Execute(job)).Returns(expectedTask);

        var service = new JobTaskService(Mock.Of<ILogger<JobTaskService>>(), executionService.Object);

        var result = service.Execute(job);

        Assert.That(result, Is.SameAs(expectedTask));
        executionService.Verify(item => item.Execute(job), Times.Once);
    }
}