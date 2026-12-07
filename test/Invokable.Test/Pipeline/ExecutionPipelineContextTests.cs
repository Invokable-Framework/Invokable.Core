using Moq;

namespace Invokable.Pipeline;

public class ExecutionPipelineContextTests
{
    [Test]
    public void Stop_marks_context_as_stopped_and_keeps_message()
    {
        var context = new ExecutionPipelineContext(Mock.Of<IJobExecutionContext>());

        context.Stop("blocked by policy");

        Assert.That(context.IsStopped, Is.True);
        Assert.That(context.StopMessage, Is.EqualTo("blocked by policy"));
    }

    [Test]
    public void Stop_rejects_empty_message()
    {
        var context = new ExecutionPipelineContext(Mock.Of<IJobExecutionContext>());

        Assert.Throws<ArgumentException>(() => context.Stop(" "));
    }
}