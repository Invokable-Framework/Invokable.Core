using Invokable.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using System.Reflection;

using Invokable.Factory;
namespace Invokable.Test.Factory;

public class JobFactoryTests
{
    [Test]
    public void CreateJob_maps_description_to_job()
    {
        var target = new object();
        var method = TargetMethod();
        var description = new JobDescription("job-1", target, method);
        var factory = CreateJobFactory();

        var result = factory.CreateJob(description);

        Assert.That(result, Is.TypeOf<Job>());
        Assert.That(result.Id, Is.EqualTo("job-1"));
        Assert.That(result.TargetObject, Is.SameAs(target));
        Assert.That(result.TargetMethod, Is.EqualTo(method));
        Assert.That(result.Name, Is.EqualTo("job-1"));
    }

    [Test]
    public void CreateJob_copies_concurrency_and_queue_settings()
    {
        var description = new JobDescription("job-1", null, TargetMethod());
        new JobDescriptionBuilder(description).TaskLimit(2).Queueable(0);
        var factory = CreateJobFactory();

        var job = (Job)factory.CreateJob(description);

        Assert.That(job.MaxConcurrency, Is.EqualTo(2));
        Assert.That(job.MaxQueueDepth, Is.EqualTo(0));
    }

    [Test]
    public void CreateJob_copies_timeout()
    {
        var description = new JobDescription("job-1", null, GetTargetMethodWithCancellationToken());
        new JobDescriptionBuilder(description).Timeout(TimeSpan.FromSeconds(30));
        var factory = CreateJobFactory();

        var job = (Job)factory.CreateJob(description);

        Assert.That(job.Timeout, Is.EqualTo(TimeSpan.FromSeconds(30)));
    }
    [Test]
    public void CreateJob_defaults_the_job_to_enabled()
    {
        var description = new JobDescription("job-1", null, TargetMethod());
        var factory = CreateJobFactory();

        var job = factory.CreateJob(description);

        Assert.That(job.Enabled, Is.True);
    }

    [Test]
    public void CreateJob_copies_the_disabled_state()
    {
        var description = new JobDescription("job-1", null, TargetMethod());
        new JobDescriptionBuilder(description).Disabled();
        var factory = CreateJobFactory();

        var job = factory.CreateJob(description);

        Assert.That(job.Enabled, Is.False);
    }

    [Test]
    public void Disabled_is_reverted_by_enabled()
    {
        var description = new JobDescription("job-1", null, TargetMethod());
        new JobDescriptionBuilder(description).Disabled().Enabled();
        var factory = CreateJobFactory();

        var job = factory.CreateJob(description);

        Assert.That(job.Enabled, Is.True);
    }
    [Test]
    public void CreateJob_maps_the_custom_name()
    {
        var description = new JobDescription("job-1", null, TargetMethod());
        new JobDescriptionBuilder(description).Name("Custom name");
        var factory = CreateJobFactory();

        var job = factory.CreateJob(description);

        Assert.That(job.Name, Is.EqualTo("Custom name"));
    }

    [Test]
    public void Id_updates_the_name_while_it_is_not_customized()
    {
        var description = new JobDescription("job-1", null, TargetMethod());
        new JobDescriptionBuilder(description).Id("report");

        Assert.That(description.Name, Is.EqualTo("report"));
    }

    [Test]
    public void Id_keeps_a_customized_name()
    {
        var description = new JobDescription("job-1", null, TargetMethod());
        new JobDescriptionBuilder(description).Name("Custom name").Id("report");

        Assert.That(description.Id, Is.EqualTo("report"));
        Assert.That(description.Name, Is.EqualTo("Custom name"));
    }

    [Test]
    public void CreateJob_copies_logger_settings()
    {
        var description = new JobDescription("job-1", null, GetTargetMethodWithCancellationToken());
        new JobDescriptionBuilder(description).ApplicationLogger();
        var factory = CreateJobFactory();

        var job = factory.CreateJob(description);

        Assert.That(job.LoggerKind, Is.EqualTo(JobLoggerKind.Application));
        Assert.That(job.Logger, Is.Null);
    }

    [Test]
    public void CreateJob_throws_configuration_exception_when_queueable_without_task_limit()
    {
        var description = new JobDescription("job-1", null, TargetMethod());
        new JobDescriptionBuilder(description).Queueable(0);
        var factory = CreateJobFactory();

        var exception = Assert.Throws<InvokableConfigurationException>(() => factory.CreateJob(description));

        Assert.That(exception!.Message, Does.Contain("job-1"));
    }

    [Test]
    public void CreateJob_calls_feature_factory_with_description_and_created_job()
    {
        var description = new JobDescription("job-1", null, TargetMethod());
        description.AddFeature(new TestFeature());
        var featureFactory = new TestFeatureFactory();
        var factory = CreateJobFactory(featureFactory);

        var job = factory.CreateJob(description);

        Assert.That(featureFactory.ReceivedJobDescription, Is.SameAs(description));
        Assert.That(featureFactory.ReceivedJob, Is.SameAs(job));
        Assert.That(featureFactory.AppliedFeature, Is.Not.Null);
    }

    [Test]
    public void CreateJob_does_not_call_feature_factory_without_matching_feature()
    {
        var description = new JobDescription("job-1", null, TargetMethod());
        description.Features[typeof(OtherFeature)] = "feature-description";
        var featureFactory = new TestFeatureFactory();
        var factory = CreateJobFactory(featureFactory);

        factory.CreateJob(description);

        Assert.That(featureFactory.InvocationCount, Is.EqualTo(0));
    }

    [Test]
    public void CreateJob_calls_feature_factory_once_per_created_job()
    {
        var description = new JobDescription("job-1", null, TargetMethod());
        description.AddFeature(new TestFeature());
        var featureFactory = new TestFeatureFactory();
        var factory = CreateJobFactory(featureFactory);

        var first = factory.CreateJob(description);
        var second = factory.CreateJob(description);

        Assert.That(featureFactory.InvocationCount, Is.EqualTo(2));
        Assert.That(featureFactory.ReceivedJob, Is.SameAs(second));
        Assert.That(featureFactory.ReceivedJob, Is.Not.SameAs(first));
    }

    private static JobFactory CreateJobFactory(params IJobFeatureFactory[] featureFactories)
    {
        return new JobFactory(NullLogger<JobFactory>.Instance, featureFactories);
    }

    private static MethodInfo TargetMethod()
    {
        return typeof(JobFactoryTests).GetMethod(nameof(TargetMethod))!;
    }

    private static MethodInfo GetTargetMethodWithCancellationToken()
    {
        return typeof(JobFactoryTests).GetMethod(nameof(TargetMethodWithCancellationToken), BindingFlags.NonPublic | BindingFlags.Static)!;
    }

    private static void TargetMethodWithCancellationToken(CancellationToken cancellationToken)
    {
    }

    private sealed class TestFeature
    {
    }

    private sealed class OtherFeature
    {
    }

    private sealed class TestFeatureFactory : JobFeatureFactory<TestFeature>
    {
        public JobDescription? ReceivedJobDescription { get; private set; }

        public IJob? ReceivedJob { get; private set; }

        public TestFeature? AppliedFeature { get; private set; }

        public int InvocationCount { get; private set; }

        public override void ApplyFeature(JobDescription jobDescription, IJob job)
        {
            InvocationCount++;
            ReceivedJobDescription = jobDescription;
            ReceivedJob = job;
            jobDescription.GetFeature<TestFeature>(out var feature);
            AppliedFeature = feature;
        }
    }
}
