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

    [Test]
    public void TaskLimit_stores_concurrency_and_returns_builder()
    {
        var description = new JobDescription("job-1", null, typeof(TestTarget).GetMethod(nameof(TestTarget.RunWithArgument))!);
        var builder = new JobDescriptionBuilder(description);

        var result = builder.TaskLimit(2);

        Assert.That(result, Is.SameAs(builder));
        Assert.That(description.MaxConcurrency, Is.EqualTo(2));
    }

    [Test]
    public void TaskLimit_throws_for_concurrency_below_one()
    {
        var description = new JobDescription("job-1", null, typeof(TestTarget).GetMethod(nameof(TestTarget.RunWithArgument))!);
        var builder = new JobDescriptionBuilder(description);

        Assert.Throws<ArgumentOutOfRangeException>(() => builder.TaskLimit(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => builder.TaskLimit(-3));
        Assert.That(description.MaxConcurrency, Is.Null);
    }

    [Test]
    public void Queueable_stores_max_queue_depth_and_returns_builder()
    {
        var description = new JobDescription("job-1", null, typeof(TestTarget).GetMethod(nameof(TestTarget.RunWithArgument))!);
        var builder = new JobDescriptionBuilder(description);

        var result = builder.Queueable(5);

        Assert.That(result, Is.SameAs(builder));
        Assert.That(description.MaxQueueDepth, Is.EqualTo(5));
    }

    [Test]
    public void Queueable_defaults_to_unbounded_queue_depth()
    {
        var description = new JobDescription("job-1", null, typeof(TestTarget).GetMethod(nameof(TestTarget.RunWithArgument))!);
        var builder = new JobDescriptionBuilder(description);

        builder.Queueable();

        Assert.That(description.MaxQueueDepth, Is.EqualTo(0));
    }

    [Test]
    public void Queueable_throws_for_negative_max_queue()
    {
        var description = new JobDescription("job-1", null, typeof(TestTarget).GetMethod(nameof(TestTarget.RunWithArgument))!);
        var builder = new JobDescriptionBuilder(description);

        Assert.Throws<ArgumentOutOfRangeException>(() => builder.Queueable(-1));
        Assert.That(description.MaxQueueDepth, Is.Null);
    }

    [Test]
    public void Timeout_stores_timeout_and_returns_builder()
    {
        var description = new JobDescription("job-1", null, typeof(TestTarget).GetMethod(nameof(TestTarget.RunWithCancellationToken))!);
        var builder = new JobDescriptionBuilder(description);

        var result = builder.Timeout(TimeSpan.FromMinutes(5));

        Assert.That(result, Is.SameAs(builder));
        Assert.That(description.Timeout, Is.EqualTo(TimeSpan.FromMinutes(5)));
    }

    [Test]
    public void Timeout_throws_for_zero_or_negative_timeout()
    {
        var description = new JobDescription("job-1", null, typeof(TestTarget).GetMethod(nameof(TestTarget.RunWithArgument))!);
        var builder = new JobDescriptionBuilder(description);

        Assert.Throws<ArgumentOutOfRangeException>(() => builder.Timeout(TimeSpan.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() => builder.Timeout(TimeSpan.FromSeconds(-1)));
        Assert.That(description.Timeout, Is.Null);
    }

    [Test]
    public void Timeout_throws_configuration_exception_when_the_target_method_has_no_cancellation_token()
    {
        var description = new JobDescription("job-1", null, typeof(TestTarget).GetMethod(nameof(TestTarget.RunWithArgument))!);
        var builder = new JobDescriptionBuilder(description);

        var exception = Assert.Throws<Invokable.Exceptions.InvokableConfigurationException>(() => builder.Timeout(TimeSpan.FromMinutes(5)));

        Assert.That(exception!.Message, Does.Contain("RunWithArgument"));
        Assert.That(exception.Message, Does.Contain("CancellationToken"));
        Assert.That(description.Timeout, Is.Null);
    }

    [Test]
    public void Timeout_accepts_target_methods_with_cancellation_token()
    {
        var description = new JobDescription("job-1", null, typeof(TestTarget).GetMethod(nameof(TestTarget.RunWithCancellationToken))!);

        new JobDescriptionBuilder(description).Timeout(TimeSpan.FromMinutes(5));

        Assert.That(description.Timeout, Is.EqualTo(TimeSpan.FromMinutes(5)));
    }

    [Test]
    public void AddFeature_stores_feature_and_returns_builder()
    {
        var description = new JobDescription("job-1", null, typeof(TestTarget).GetMethod(nameof(TestTarget.RunWithArgument))!);
        var builder = new JobDescriptionBuilder(description);
        var feature = new object();

        var result = builder.AddFeature(feature);

        Assert.That(result, Is.SameAs(builder));
        Assert.That(description.Features[typeof(object)], Is.SameAs(feature));
    }

    [Test]
    public void NullLogger_sets_kind_and_returns_builder()
    {
        var description = new JobDescription("job-1", null, typeof(TestTarget).GetMethod(nameof(TestTarget.RunWithArgument))!);
        var builder = new JobDescriptionBuilder(description);

        var result = builder.NullLogger();

        Assert.That(result, Is.SameAs(builder));
        Assert.That(description.LoggerKind, Is.EqualTo(JobLoggerKind.Null));
        Assert.That(description.Logger, Is.Null);
    }

    [Test]
    public void ApplicationLogger_sets_kind_and_returns_builder()
    {
        var description = new JobDescription("job-1", null, typeof(TestTarget).GetMethod(nameof(TestTarget.RunWithArgument))!);
        var builder = new JobDescriptionBuilder(description);

        var result = builder.ApplicationLogger();

        Assert.That(result, Is.SameAs(builder));
        Assert.That(description.LoggerKind, Is.EqualTo(JobLoggerKind.Application));
        Assert.That(description.Logger, Is.Null);
    }

    [Test]
    public void UseLogger_sets_custom_logger_and_returns_builder()
    {
        var description = new JobDescription("job-1", null, typeof(TestTarget).GetMethod(nameof(TestTarget.RunWithArgument))!);
        var builder = new JobDescriptionBuilder(description);
        var logger = Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance;

        var result = builder.UseLogger(logger);

        Assert.That(result, Is.SameAs(builder));
        Assert.That(description.LoggerKind, Is.EqualTo(JobLoggerKind.Custom));
        Assert.That(description.Logger, Is.SameAs(logger));
    }

    [Test]
    public void UseLogger_throws_for_null_logger()
    {
        var description = new JobDescription("job-1", null, typeof(TestTarget).GetMethod(nameof(TestTarget.RunWithArgument))!);
        var builder = new JobDescriptionBuilder(description);

        Assert.Throws<ArgumentNullException>(() => builder.UseLogger(null!));
        Assert.That(description.LoggerKind, Is.EqualTo(JobLoggerKind.Null));
    }

    private sealed class TestTarget
    {
        public string RunWithArgument(string message) => message;

        public string RunWithOptionalArgument(string? optionalValue) => optionalValue ?? "empty";

        public string RunWithCancellationToken(CancellationToken cancellationToken) => "token";
    }
}