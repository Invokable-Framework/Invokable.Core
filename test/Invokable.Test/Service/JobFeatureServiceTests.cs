using Invokable.Configuration;
using Invokable.Storages;
using Invokable.Storages.Records;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Service;

public class JobFeatureServiceTests
{
    [Test]
    public async Task GetFeatureAsync_deserializes_the_persisted_feature_from_the_store()
    {
        var jobId = Guid.NewGuid().ToString();
        var store = new Mock<IJobFeatureStore>();
        store
            .Setup(item => item.ReadForJobAsync(jobId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, string> { [typeof(TestJobFeature).FullName!] = """{"MaxAttempts":5}""" });
        var service = new JobFeatureService(store.Object);

        var feature = await service.GetFeatureAsync<TestJobFeature>(jobId);

        Assert.That(feature, Is.Not.Null);
        Assert.That(feature!.MaxAttempts, Is.EqualTo(5));
    }

    [Test]
    public async Task GetFeatureAsync_returns_null_when_the_store_has_no_feature()
    {
        var store = new Mock<IJobFeatureStore>();
        store
            .Setup(item => item.ReadForJobAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, string>());
        var service = new JobFeatureService(store.Object);

        var feature = await service.GetFeatureAsync<TestJobFeature>("job-1");

        Assert.That(feature, Is.Null);
    }

    [Test]
    public async Task GetFeatureAsync_falls_back_to_the_attached_feature_of_the_description_without_a_store()
    {
        var collection = new JobDescriptionCollection();
        var builder = collection.Add((Func<string, string>)(message => message));
        builder.Id("job-1").AddFeature(new TestJobFeature(3));
        var service = new JobFeatureService(descriptions: collection);

        var feature = await service.GetFeatureAsync<TestJobFeature>("job-1");

        Assert.That(feature, Is.Not.Null);
        Assert.That(feature!.MaxAttempts, Is.EqualTo(3));
    }

    [Test]
    public void GetFeature_returns_the_attached_feature_of_the_description_synchronously()
    {
        var collection = new JobDescriptionCollection();
        var builder = collection.Add((Func<string, string>)(message => message));
        builder.Id("job-1").AddFeature(new TestJobFeature(3));
        var service = new JobFeatureService(descriptions: collection);

        var feature = service.GetFeature<TestJobFeature>("job-1");

        Assert.That(feature, Is.Not.Null);
        Assert.That(feature!.MaxAttempts, Is.EqualTo(3));
    }

    public sealed record TestJobFeature(int MaxAttempts);
}
