using Invokable.Exceptions;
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

    [Test]
    public void Parameter_stores_default_argument_and_returns_builder()
    {
        var description = new JobDescription("job-1", null, typeof(TestTarget).GetMethod(nameof(TestTarget.RunWithArgument))!);
        var builder = new JobDescriptionBuilder(description);

        var result = builder.Parameter("message", "hello");

        Assert.That(result, Is.SameAs(builder));
        Assert.That(description.DefaultArguments["message"], Is.EqualTo("hello"));
    }

    [Test]
    public void Parameter_is_chainable_and_last_value_wins()
    {
        var description = new JobDescription("job-1", null, typeof(TestTarget).GetMethod(nameof(TestTarget.RunWithArgument))!);
        var builder = new JobDescriptionBuilder(description);

        builder.Parameter("message", "first").Parameter("message", "second");

        Assert.That(description.DefaultArguments["message"], Is.EqualTo("second"));
    }

    [Test]
    public void Parameter_throws_job_argument_mismatch_exception_for_unknown_parameter_name()
    {
        var description = new JobDescription("job-1", null, typeof(TestTarget).GetMethod(nameof(TestTarget.RunWithArgument))!);
        var builder = new JobDescriptionBuilder(description);

        var exception = Assert.Throws<JobArgumentMismatchException>(() => builder.Parameter("unknown", "value"));

        Assert.That(exception!.ArgumentName, Is.EqualTo("unknown"));
        Assert.That(exception.Message, Does.Contain("RunWithArgument"));
        Assert.That(description.DefaultArguments, Is.Empty);
    }

    [Test]
    public void Parameter_accepts_null_for_nullable_parameter()
    {
        var description = new JobDescription("job-1", null, typeof(TestTarget).GetMethod(nameof(TestTarget.RunWithOptionalArgument))!);

        new JobDescriptionBuilder(description).Parameter("optionalValue", null);

        Assert.That(description.DefaultArguments.ContainsKey("optionalValue"), Is.True);
        Assert.That(description.DefaultArguments["optionalValue"], Is.Null);
    }

    private sealed class TestTarget
    {
        public string RunWithArgument(string message) => message;

        public string RunWithOptionalArgument(string? optionalValue) => optionalValue ?? "empty";
    }
}