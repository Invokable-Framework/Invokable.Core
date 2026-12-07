using Invokable.Conditions;
using Microsoft.Extensions.Logging;
using Moq;

namespace Invokable.Service;

public class JobExecutionConditionServiceTests
{
    [Test]
    public void CheckExecutionConditions_returns_ready_when_all_groups_pass()
    {
        var group = new Mock<IExecutionConditionGroup>();
        var service = CreateService(group.Object);

        var result = service.CheckExecutionConditions(Mock.Of<IJobExecutionContext>());

        Assert.That(result, Is.EqualTo(ExecutionConditionResult.Ready));
        group.Verify(item => item.CheckExecutionConditions(It.IsAny<IExecutionConditionContext>()), Times.Once);
    }

    [Test]
    public void CheckExecutionConditions_returns_not_ready_when_a_group_rejects_execution()
    {
        var group = new Mock<IExecutionConditionGroup>();
        group
            .Setup(item => item.CheckExecutionConditions(It.IsAny<IExecutionConditionContext>()))
            .Callback<IExecutionConditionContext>(context => context.SetNotReady("blocked"));
        var service = CreateService(group.Object);

        var result = service.CheckExecutionConditions(Mock.Of<IJobExecutionContext>());

        Assert.That(result.Status, Is.EqualTo(ExecutionConditionStatus.NotReady));
        Assert.That(result.Message, Is.EqualTo("blocked"));
    }

    [Test]
    public void CheckExecutionConditions_returns_not_ready_when_a_group_throws()
    {
        var group = new Mock<IExecutionConditionGroup>();
        group
            .Setup(item => item.CheckExecutionConditions(It.IsAny<IExecutionConditionContext>()))
            .Throws<InvalidOperationException>();
        var service = CreateService(group.Object);

        var result = service.CheckExecutionConditions(Mock.Of<IJobExecutionContext>());

        Assert.That(result.Status, Is.EqualTo(ExecutionConditionStatus.NotReady));
        Assert.That(result.Message, Does.Contain("error occurred"));
    }

    [Test]
    public void CheckExecutionConditions_does_not_check_later_groups_after_rejection()
    {
        var rejectedGroup = new Mock<IExecutionConditionGroup>();
        rejectedGroup
            .Setup(item => item.CheckExecutionConditions(It.IsAny<IExecutionConditionContext>()))
            .Callback<IExecutionConditionContext>(context => context.SetNotReady("blocked"));
        var laterGroup = new Mock<IExecutionConditionGroup>();
        var service = CreateService(rejectedGroup.Object, laterGroup.Object);

        service.CheckExecutionConditions(Mock.Of<IJobExecutionContext>());

        laterGroup.Verify(item => item.CheckExecutionConditions(It.IsAny<IExecutionConditionContext>()), Times.Never);
    }

    private static JobExecutionConditionService CreateService(params IExecutionConditionGroup[] groups)
    {
        return new JobExecutionConditionService(
            Mock.Of<ILogger<JobExecutionConditionService>>(),
            groups);
    }
}
