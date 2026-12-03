namespace Invokable.Tests;

public class JobTests
{
    [Test]
    public void Job_implements_IJob()
    {
        Assert.That(new Job(), Is.AssignableTo<IJob>());
    }
}