using System.Reflection;

namespace Invokable.Configuration;

public class JobDescriptionBuilderTests
{
    [Test]
    public void Id_sets_description_id_and_returns_builder()
    {
        var description = new JobDescription("initial-id", null, typeof(JobDescriptionBuilderTests).GetMethod(nameof(Id_sets_description_id_and_returns_builder))!);
        var builder = new JobDescriptionBuilder(description);

        var result = builder.Id("job-1");

        Assert.That(result, Is.SameAs(builder));
        Assert.That(description.Id, Is.EqualTo("job-1"));
    }
}