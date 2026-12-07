using Invokable.Conditions;
using Microsoft.Extensions.Logging;
using Moq;

namespace Invokable.Conditions;

public class ExecutionConditionGroupTests
{
    [Test]
    public void CheckExecutionConditions_keeps_ready_result_when_all_conditions_pass()
    {
        var condition = new Mock<IExecutionCondition>();
        var context = new ExecutionConditionContext(Mock.Of<IJobExecutionContext>());
        var group = new ExecutionConditionGroup(
            Mock.Of<ILogger<ExecutionConditionGroup>>(),
            new[] { condition.Object });

        group.CheckExecutionConditions(context);

        Assert.That(context.Result, Is.EqualTo(ExecutionConditionResult.Ready));
        condition.Verify(item => item.CheckCondition(context), Times.Once);
    }

    [Test]
    public void CheckExecutionConditions_stops_after_condition_sets_not_ready()
    {
        var firstCondition = new Mock<IExecutionCondition>();
        firstCondition
            .Setup(item => item.CheckCondition(It.IsAny<IExecutionConditionContext>()))
            .Callback<IExecutionConditionContext>(conditionContext => conditionContext.SetNotReady("blocked"));
        var secondCondition = new Mock<IExecutionCondition>();
        var context = new ExecutionConditionContext(Mock.Of<IJobExecutionContext>());
        var group = new ExecutionConditionGroup(
            Mock.Of<ILogger<ExecutionConditionGroup>>(),
            new[] { firstCondition.Object, secondCondition.Object });

        group.CheckExecutionConditions(context);

        Assert.That(context.Result.Status, Is.EqualTo(ExecutionConditionStatus.NotReady));
        Assert.That(context.Result.Message, Is.EqualTo("blocked"));
        secondCondition.Verify(item => item.CheckCondition(It.IsAny<IExecutionConditionContext>()), Times.Never);
    }

    [Test]
    public void CheckExecutionConditions_marks_result_not_ready_when_condition_throws()
    {
        var condition = new Mock<IExecutionCondition>();
        condition
            .Setup(item => item.CheckCondition(It.IsAny<IExecutionConditionContext>()))
            .Throws<InvalidOperationException>();
        var context = new ExecutionConditionContext(Mock.Of<IJobExecutionContext>());
        var group = new ExecutionConditionGroup(
            Mock.Of<ILogger<ExecutionConditionGroup>>(),
            new[] { condition.Object });

        group.CheckExecutionConditions(context);

        Assert.That(context.Result.Status, Is.EqualTo(ExecutionConditionStatus.NotReady));
        Assert.That(context.Result.Message, Does.Contain("error occurred"));
    }
}
