using Invokable.Configuration;
using NUnit.Framework;
using System;
using System.Linq;
using System.Threading.Tasks;

using Invokable.Service;
namespace Invokable.Test.Service;

public class JobFeatureServiceTests
{
    [Test]
    public async Task GetFeatureAsync_reads_the_attached_feature_of_the_description()
    {
        var collection = new JobDescriptionCollection();
        var builder = collection.Add((Func<string, string>)(message => message));
        builder.Id("job-1").AddFeature(new TestJobFeature(3));
        var service = new JobFeatureService(descriptions: collection.ReadAll().ToArray());

        var feature = await service.GetFeatureAsync<TestJobFeature>("job-1");

        Assert.That(feature, Is.Not.Null);
        Assert.That(feature!.MaxAttempts, Is.EqualTo(3));
    }

    [Test]
    public async Task GetFeatureAsync_reads_the_feature_from_any_supplied_description()
    {
        var first = new JobDescriptionCollection();
        var firstBuilder = first.Add((Func<string, string>)(message => message));
        firstBuilder.Id("job-1");
        var second = new JobDescriptionCollection();
        var secondBuilder = second.Add((Func<string, string>)(message => message));
        secondBuilder.Id("job-2").AddFeature(new TestJobFeature(4));
        var service = new JobFeatureService(descriptions: first.ReadAll().Concat(second.ReadAll()).ToArray());

        var feature = await service.GetFeatureAsync<TestJobFeature>("job-2");

        Assert.That(feature, Is.Not.Null);
        Assert.That(feature!.MaxAttempts, Is.EqualTo(4));
    }

    [Test]
    public async Task GetFeatureAsync_returns_null_when_no_description_is_registered()
    {
        var service = new JobFeatureService();

        var feature = await service.GetFeatureAsync<TestJobFeature>("job-1");

        Assert.That(feature, Is.Null);
    }

    [Test]
    public async Task GetFeatureAsync_returns_null_when_the_description_has_no_feature()
    {
        var collection = new JobDescriptionCollection();
        var builder = collection.Add((Func<string, string>)(message => message));
        builder.Id("job-1");
        var service = new JobFeatureService(descriptions: collection.ReadAll().ToArray());

        var feature = await service.GetFeatureAsync<TestJobFeature>("job-1");

        Assert.That(feature, Is.Null);
    }

    [Test]
    public void GetFeature_returns_the_attached_feature_of_the_description_synchronously()
    {
        var collection = new JobDescriptionCollection();
        var builder = collection.Add((Func<string, string>)(message => message));
        builder.Id("job-1").AddFeature(new TestJobFeature(3));
        var service = new JobFeatureService(descriptions: collection.ReadAll().ToArray());

        var feature = service.GetFeature<TestJobFeature>("job-1");

        Assert.That(feature, Is.Not.Null);
        Assert.That(feature!.MaxAttempts, Is.EqualTo(3));
    }

    public sealed record TestJobFeature(int MaxAttempts);
}
