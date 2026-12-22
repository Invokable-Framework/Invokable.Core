using Moq;

using Invokable.Pipeline;
namespace Invokable.Test.Pipeline;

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

    [Test]
    public void Items_references_items_from_execution_context()
    {
        var items = new Dictionary<object, object>();
        var executionContext = Mock.Of<IJobExecutionContext>(item => item.Items == items);
        var context = new ExecutionPipelineContext(executionContext);

        context.Items["key"] = "value";

        Assert.That(context.Items, Is.SameAs(items));
        Assert.That(items["key"], Is.EqualTo("value"));
    }
}