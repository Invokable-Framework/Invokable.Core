using Moq;

using Invokable.Conditions;
namespace Invokable.Test.Conditions;

public class ExecutionConditionContextTests
{
    [Test]
    public void Constructor_starts_ready_and_keeps_execution_context()
    {
        var executionContext = Mock.Of<IJobExecutionContext>();

        var context = new ExecutionConditionContext(executionContext);

        Assert.That(context.JobExecutionContext, Is.SameAs(executionContext));
        Assert.That(context.Result, Is.EqualTo(ExecutionConditionResult.Ready));
        Assert.That(context.Result.CanExecute, Is.True);
    }

    [Test]
    public void SetNotReady_sets_status_message_and_can_execute_flag()
    {
        var context = new ExecutionConditionContext(Mock.Of<IJobExecutionContext>());

        context.SetNotReady("outside window");

        Assert.That(context.Result.Status, Is.EqualTo(ExecutionConditionStatus.NotReady));
        Assert.That(context.Result.Message, Is.EqualTo("outside window"));
        Assert.That(context.Result.CanExecute, Is.False);
    }
}