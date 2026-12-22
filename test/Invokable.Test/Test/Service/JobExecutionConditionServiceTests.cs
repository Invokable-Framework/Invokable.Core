using Invokable.Conditions;
using Microsoft.Extensions.Logging;
using Moq;

using Invokable.Service;
namespace Invokable.Test.Service;

public class JobExecutionConditionServiceTests
{
    [Test]
    public async Task CheckExecutionConditionsAsync_returns_ready_when_all_groups_pass()
    {
        var group = new Mock<IExecutionConditionGroup>();
        var service = CreateService(group.Object);

        group
            .Setup(item => item.CheckExecutionConditionsAsync(It.IsAny<IExecutionConditionContext>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var result = await service.CheckExecutionConditionsAsync(Mock.Of<IJobExecutionContext>());

        Assert.That(result, Is.EqualTo(ExecutionConditionResult.Ready));
        group.Verify(item => item.CheckExecutionConditionsAsync(It.IsAny<IExecutionConditionContext>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task CheckExecutionConditionsAsync_returns_not_ready_when_a_group_rejects_execution()
    {
        var group = new Mock<IExecutionConditionGroup>();
        group
            .Setup(item => item.CheckExecutionConditionsAsync(It.IsAny<IExecutionConditionContext>(), It.IsAny<CancellationToken>()))
            .Callback<IExecutionConditionContext, CancellationToken>((context, _) => context.SetNotReady("blocked"))
            .Returns(Task.CompletedTask);
        var service = CreateService(group.Object);

        var result = await service.CheckExecutionConditionsAsync(Mock.Of<IJobExecutionContext>());

        Assert.That(result.Status, Is.EqualTo(ExecutionConditionStatus.NotReady));
        Assert.That(result.Message, Is.EqualTo("blocked"));
    }

    [Test]
    public async Task CheckExecutionConditionsAsync_returns_not_ready_when_a_group_throws()
    {
        var group = new Mock<IExecutionConditionGroup>();
        group
            .Setup(item => item.CheckExecutionConditionsAsync(It.IsAny<IExecutionConditionContext>(), It.IsAny<CancellationToken>()))
            .Throws<InvalidOperationException>();
        var service = CreateService(group.Object);

        var result = await service.CheckExecutionConditionsAsync(Mock.Of<IJobExecutionContext>());

        Assert.That(result.Status, Is.EqualTo(ExecutionConditionStatus.NotReady));
        Assert.That(result.Message, Does.Contain("error occurred"));
    }

    [Test]
    public async Task CheckExecutionConditionsAsync_does_not_check_later_groups_after_rejection()
    {
        var rejectedGroup = new Mock<IExecutionConditionGroup>();
        rejectedGroup
            .Setup(item => item.CheckExecutionConditionsAsync(It.IsAny<IExecutionConditionContext>(), It.IsAny<CancellationToken>()))
            .Callback<IExecutionConditionContext, CancellationToken>((context, _) => context.SetNotReady("blocked"))
            .Returns(Task.CompletedTask);
        var laterGroup = new Mock<IExecutionConditionGroup>();
        var service = CreateService(rejectedGroup.Object, laterGroup.Object);

        await service.CheckExecutionConditionsAsync(Mock.Of<IJobExecutionContext>());

        laterGroup.Verify(item => item.CheckExecutionConditionsAsync(It.IsAny<IExecutionConditionContext>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task CheckExecutionConditionsAsync_propagates_requested_cancellation()
    {
        using var cancellationSource = new CancellationTokenSource();
        cancellationSource.Cancel();
        var group = new Mock<IExecutionConditionGroup>();
        group
            .Setup(item => item.CheckExecutionConditionsAsync(It.IsAny<IExecutionConditionContext>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException(cancellationSource.Token));
        var service = CreateService(group.Object);

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            service.CheckExecutionConditionsAsync(Mock.Of<IJobExecutionContext>(), cancellationSource.Token));
    }

    private static JobExecutionConditionService CreateService(params IExecutionConditionGroup[] groups)
    {
        return new JobExecutionConditionService(
            Mock.Of<ILogger<JobExecutionConditionService>>(),
            groups);
    }
}
