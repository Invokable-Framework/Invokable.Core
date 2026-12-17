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

public class GlobalFeatureServiceTests
{
    [Test]
    public async Task GetFeatureAsync_deserializes_the_persisted_feature_from_the_store()
    {
        var store = new Mock<IJobFeatureStore>();
        store
            .Setup(item => item.ReadGlobalsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, string> { [typeof(TestGlobalFeature).FullName!] = """{"Days":7}""" });
        var service = new GlobalFeatureService(new Dictionary<object, object?>(), store.Object);

        var feature = await service.GetFeatureAsync<TestGlobalFeature>();

        Assert.That(feature, Is.Not.Null);
        Assert.That(feature!.Days, Is.EqualTo(7));
    }

    [Test]
    public async Task GetFeatureAsync_falls_back_to_the_builder_attachment_without_a_store()
    {
        var features = new Dictionary<object, object?> { [typeof(TestGlobalFeature)] = new TestGlobalFeature(14) };
        var service = new GlobalFeatureService(features);

        var feature = await service.GetFeatureAsync<TestGlobalFeature>();

        Assert.That(feature, Is.Not.Null);
        Assert.That(feature!.Days, Is.EqualTo(14));
    }

    [Test]
    public void GetFeature_returns_the_persisted_feature_synchronously()
    {
        var store = new Mock<IJobFeatureStore>();
        store
            .Setup(item => item.ReadGlobalsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, string> { [typeof(TestGlobalFeature).FullName!] = """{"Days":21}""" });
        var service = new GlobalFeatureService(new Dictionary<object, object?>(), store.Object);

        var feature = service.GetFeature<TestGlobalFeature>();

        Assert.That(feature, Is.Not.Null);
        Assert.That(feature!.Days, Is.EqualTo(21));
    }

    public sealed record TestGlobalFeature(int Days);
}
