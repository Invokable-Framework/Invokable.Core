using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using Invokable.Service;
namespace Invokable.Test.Service;

public class GlobalFeatureServiceTests
{
    [Test]
    public async Task GetFeatureAsync_reads_the_builder_attachment()
    {
        var features = new Dictionary<object, object?> { [typeof(TestGlobalFeature)] = new TestGlobalFeature(14) };
        var service = new GlobalFeatureService(features);

        var feature = await service.GetFeatureAsync<TestGlobalFeature>();

        Assert.That(feature, Is.Not.Null);
        Assert.That(feature!.Days, Is.EqualTo(14));
    }

    [Test]
    public async Task GetFeatureAsync_returns_null_when_no_global_feature_is_attached()
    {
        var service = new GlobalFeatureService(new Dictionary<object, object?>());

        var feature = await service.GetFeatureAsync<TestGlobalFeature>();

        Assert.That(feature, Is.Null);
    }

    [Test]
    public void GetFeature_reads_the_builder_attachment_synchronously()
    {
        var features = new Dictionary<object, object?> { [typeof(TestGlobalFeature)] = new TestGlobalFeature(21) };
        var service = new GlobalFeatureService(features);

        var feature = service.GetFeature<TestGlobalFeature>();

        Assert.That(feature, Is.Not.Null);
        Assert.That(feature!.Days, Is.EqualTo(21));
    }

    public sealed record TestGlobalFeature(int Days);
}
