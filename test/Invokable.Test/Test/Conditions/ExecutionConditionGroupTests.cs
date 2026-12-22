using Invokable.Conditions;
using Microsoft.Extensions.Logging;
using Moq;

namespace Invokable.Test.Conditions;

public class ExecutionConditionGroupTests
{
    [Test]
    public async Task CheckExecutionConditionsAsync_keeps_ready_result_when_all_conditions_pass()
    {
        var condition = new Mock<IExecutionCondition>();
        var context = new ExecutionConditionContext(Mock.Of<IJobExecutionContext>());
        var group = new ExecutionConditionGroup(
            Mock.Of<ILogger<ExecutionConditionGroup>>(),
            new[] { condition.Object });

        condition
            .Setup(item => item.CheckConditionAsync(context, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await group.CheckExecutionConditionsAsync(context);

        Assert.That(context.Result, Is.EqualTo(ExecutionConditionResult.Ready));
        condition.Verify(item => item.CheckConditionAsync(context, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task CheckExecutionConditionsAsync_stops_after_condition_sets_not_ready()
    {
        var firstCondition = new Mock<IExecutionCondition>();
        firstCondition
            .Setup(item => item.CheckConditionAsync(It.IsAny<IExecutionConditionContext>(), It.IsAny<CancellationToken>()))
            .Callback<IExecutionConditionContext, CancellationToken>((conditionContext, _) => conditionContext.SetNotReady("blocked"))
            .Returns(Task.CompletedTask);
        var secondCondition = new Mock<IExecutionCondition>();
        var context = new ExecutionConditionContext(Mock.Of<IJobExecutionContext>());
        var group = new ExecutionConditionGroup(
            Mock.Of<ILogger<ExecutionConditionGroup>>(),
            new[] { firstCondition.Object, secondCondition.Object });

        await group.CheckExecutionConditionsAsync(context);

        Assert.That(context.Result.Status, Is.EqualTo(ExecutionConditionStatus.NotReady));
        Assert.That(context.Result.Message, Is.EqualTo("blocked"));
        secondCondition.Verify(item => item.CheckConditionAsync(It.IsAny<IExecutionConditionContext>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task CheckExecutionConditionsAsync_marks_result_not_ready_when_condition_throws()
    {
        var condition = new Mock<IExecutionCondition>();
        condition
            .Setup(item => item.CheckConditionAsync(It.IsAny<IExecutionConditionContext>(), It.IsAny<CancellationToken>()))
            .Throws<InvalidOperationException>();
        var context = new ExecutionConditionContext(Mock.Of<IJobExecutionContext>());
        var group = new ExecutionConditionGroup(
            Mock.Of<ILogger<ExecutionConditionGroup>>(),
            new[] { condition.Object });

        await group.CheckExecutionConditionsAsync(context);

        Assert.That(context.Result.Status, Is.EqualTo(ExecutionConditionStatus.NotReady));
        Assert.That(context.Result.Message, Does.Contain("error occurred"));
    }
}
