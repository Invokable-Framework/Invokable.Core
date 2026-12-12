using Invokable.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using System.Reflection;

namespace Invokable.Factory;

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
    public void CreateJob_without_feature_factories_creates_empty_features()
    {
        var description = new JobDescription("job-1", null, TargetMethod());
        var factory = CreateJobFactory();

        var job = (Job)factory.CreateJob(description);

        Assert.That(job.Features, Is.Empty);
    }

    [Test]
    public void CreateJob_builds_feature_with_matching_factory()
    {
        var description = new JobDescription("job-1", null, TargetMethod());
        description.Features[typeof(TestFeature)] = "feature-description";
        var featureFactory = new TestFeatureFactory();
        var factory = CreateJobFactory(featureFactory);

        var job = (Job)factory.CreateJob(description);

        Assert.That(job.Features, Has.Count.EqualTo(1));
        Assert.That(job.Features[typeof(TestFeature)], Is.SameAs(featureFactory.BuiltFeature));
    }

    [Test]
    public void CreateJob_passes_null_feature_description_to_factory()
    {
        var description = new JobDescription("job-1", null, TargetMethod());
        description.Features[typeof(TestFeature)] = null;
        var featureFactory = new TestFeatureFactory();
        var factory = CreateJobFactory(featureFactory);

        var job = (Job)factory.CreateJob(description);

        Assert.That(featureFactory.ReceivedDescription, Is.Null);
        Assert.That(job.Features[typeof(TestFeature)], Is.SameAs(featureFactory.BuiltFeature));
    }

    [Test]
    public void CreateJob_drops_feature_without_matching_factory()
    {
        var description = new JobDescription("job-1", null, TargetMethod());
        description.Features[typeof(OtherFeature)] = "feature-description";
        var factory = CreateJobFactory(new TestFeatureFactory());

        var job = (Job)factory.CreateJob(description);

        Assert.That(job.Features, Is.Empty);
    }

    [Test]
    public void CreateJob_does_not_share_features_dictionary_with_description()
    {
        var description = new JobDescription("job-1", null, TargetMethod());
        description.Features[typeof(TestFeature)] = "before";
        var featureFactory = new TestFeatureFactory();
        var factory = CreateJobFactory(featureFactory);

        var job = (Job)factory.CreateJob(description);
        description.Features[typeof(TestFeature)] = "after";

        Assert.That(job.Features, Has.Count.EqualTo(1));
        Assert.That(job.Features[typeof(TestFeature)], Is.SameAs(featureFactory.BuiltFeature));
    }

    private static JobFactory CreateJobFactory(params IJobFeatureFactory[] featureFactories)
    {
        return new JobFactory(NullLogger<JobFactory>.Instance, featureFactories);
    }

    private static MethodInfo TargetMethod()
    {
        return typeof(JobFactoryTests).GetMethod(nameof(TargetMethod))!;
    }

    private sealed class TestFeature
    {
    }

    private sealed class OtherFeature
    {
    }

    private sealed class TestFeatureFactory : JobFeatureFactory<TestFeature>
    {
        public object? ReceivedDescription { get; private set; }

        public TestFeature? BuiltFeature { get; private set; }

        public override object CreateFeature(object? featureDescription)
        {
            ReceivedDescription = featureDescription;
            BuiltFeature = new TestFeature();
            return BuiltFeature;
        }
    }
}
