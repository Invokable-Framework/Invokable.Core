using System.Reflection;

using Invokable.Configuration;
namespace Invokable.Abstractions.Test.Configuration;

public class JobDescriptionTests
{
    [Test]
    public void Constructor_stores_id_target_and_method()
    {
        var target = new object();
        var method = typeof(JobDescriptionTests).GetMethod(nameof(Constructor_stores_id_target_and_method), BindingFlags.Instance | BindingFlags.Public)!;

        var description = new JobDescription("job-1", target, method);

        Assert.That(description.TargetObject, Is.SameAs(target));
        Assert.That(description.TargetMethod, Is.EqualTo(method));
        Assert.That(description.Id, Is.EqualTo("job-1"));
        Assert.That(description.TargetObjectLifetime, Is.EqualTo(TargetObjectLifetime.Singleton));
        Assert.That(description.Features, Is.Empty);
    }

    [Test]
    public void Job_without_target_object_uses_scoped_lifetime_by_default()
    {
        var description = CreateDescription();

        Assert.That(description.TargetObjectLifetime, Is.EqualTo(TargetObjectLifetime.Scoped));
    }

    [Test]
    public void AsSingleton_sets_singleton_lifetime()
    {
        var description = CreateDescription();

        new JobDescriptionBuilder(description).AsSingleton();

        Assert.That(description.TargetObjectLifetime, Is.EqualTo(TargetObjectLifetime.Singleton));
    }

    [Test]
    public void AsScoped_keeps_scoped_lifetime_without_target_object()
    {
        var description = CreateDescription();

        new JobDescriptionBuilder(description).AsScoped();

        Assert.That(description.TargetObjectLifetime, Is.EqualTo(TargetObjectLifetime.Scoped));
    }

    [Test]
    public void AsScoped_rejects_explicit_target_object()
    {
        var description = new JobDescription(
            "job-1",
            new object(),
            typeof(JobDescriptionTests).GetMethod(nameof(Constructor_stores_id_target_and_method), BindingFlags.Instance | BindingFlags.Public)!);

        var exception = Assert.Throws<InvalidOperationException>(() => new JobDescriptionBuilder(description).AsScoped());

        Assert.That(exception!.Message, Does.Contain("TargetObject"));
    }

    [Test]
    public void AddFeature_stores_feature_by_type_and_returns_description()
    {
        var description = CreateDescription();
        var feature = new TestFeature("value");

        var result = description.AddFeature(feature);

        Assert.That(result, Is.SameAs(description));
        Assert.That(description.Features[typeof(TestFeature)], Is.SameAs(feature));
    }

    [Test]
    public void GetFeature_returns_stored_feature()
    {
        var description = CreateDescription();
        var feature = new TestFeature("value");
        description.AddFeature(feature);

        description.GetFeature<TestFeature>(out var result);

        Assert.That(result, Is.SameAs(feature));
    }

    [Test]
    public void AddFeature_replaces_existing_feature_of_same_type()
    {
        var description = CreateDescription();
        var firstFeature = new TestFeature("first");
        var secondFeature = new TestFeature("second");

        description.AddFeature(firstFeature).AddFeature(secondFeature);

        description.GetFeature<TestFeature>(out var result);

        Assert.That(result, Is.SameAs(secondFeature));
    }

    [Test]
    public void GetFeature_returns_null_when_feature_is_not_present()
    {
        var description = CreateDescription();

        description.GetFeature<TestFeature>(out var result);

        Assert.That(result, Is.Null);
    }

    private static JobDescription CreateDescription()
    {
        return new JobDescription(
            "job-1",
            null,
            typeof(JobDescriptionTests).GetMethod(nameof(Constructor_stores_id_target_and_method), BindingFlags.Instance | BindingFlags.Public)!);
    }

    private sealed record TestFeature(string Value);
}