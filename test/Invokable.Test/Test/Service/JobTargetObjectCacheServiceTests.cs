using Invokable.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using System.Collections.Generic;

using Invokable.Service;
namespace Invokable.Test.Service;

public class JobTargetObjectCacheServiceTests
{
    [Test]
    public void GetTargetObject_returns_explicit_target_without_taking_ownership()
    {
        var target = new DisposableTarget();
        var job = CreateJob<DisposableTarget>(target, TargetObjectLifetime.Singleton, nameof(DisposableTarget.GetValue));
        using var cache = new JobTargetObjectCacheService(Mock.Of<IServiceProvider>());

        var result = cache.GetTargetObject(job, Mock.Of<IServiceProvider>());
        cache.ReleaseTargetObject(job, result);

        Assert.That(result, Is.SameAs(target));
        Assert.That(target.DisposeCount, Is.EqualTo(0));
    }

    [Test]
    public void ReleaseTargetObject_disposes_scoped_target()
    {
        var job = CreateJob<DisposableTarget>(null, TargetObjectLifetime.Scoped, nameof(DisposableTarget.GetValue));
        using var cache = new JobTargetObjectCacheService(Mock.Of<IServiceProvider>());

        var target = (DisposableTarget)cache.GetTargetObject(job, Mock.Of<IServiceProvider>())!;
        cache.ReleaseTargetObject(job, target);

        Assert.That(target.DisposeCount, Is.EqualTo(1));
    }

    [Test]
    public void Dispose_disposes_created_singleton_once()
    {
        var job = CreateJob<DisposableTarget>(null, TargetObjectLifetime.Singleton, nameof(DisposableTarget.GetValue));
        using var cache = new JobTargetObjectCacheService(Mock.Of<IServiceProvider>());

        var target = (DisposableTarget)cache.GetTargetObject(job, Mock.Of<IServiceProvider>())!;
        cache.ReleaseTargetObject(job, target);
        cache.Dispose();
        cache.Dispose();

        Assert.That(target.DisposeCount, Is.EqualTo(1));
    }

    [Test]
    public void GetTargetObject_returns_null_for_static_method()
    {
        var method = typeof(StaticTarget).GetMethod(nameof(StaticTarget.Run))!;
        var job = new Job("job-1", null, method, TargetObjectLifetime.Scoped);
        using var cache = new JobTargetObjectCacheService(Mock.Of<IServiceProvider>());

        var result = cache.GetTargetObject(job, Mock.Of<IServiceProvider>());

        Assert.That(result, Is.Null);
    }

    [Test]
    public void GetTargetObject_fails_when_constructor_dependency_cannot_be_resolved()
    {
        var job = CreateJob<MissingDependencyTarget>(null, TargetObjectLifetime.Scoped, nameof(MissingDependencyTarget.GetValue));
        var serviceProvider = Mock.Of<IServiceProvider>();
        using var cache = new JobTargetObjectCacheService(serviceProvider);

        var exception = Assert.Throws<TargetObjectCreationException>(() => cache.GetTargetObject(job, serviceProvider));

        Assert.That(exception!.TargetType, Is.EqualTo(typeof(MissingDependencyTarget)));
        Assert.That(exception.JobName, Is.EqualTo(job.Name));
        Assert.That(exception.InnerException, Is.Not.Null);
        Assert.That(exception.Message, Does.Contain(nameof(MissingDependencyTarget)));
    }

    [Test]
    public void GetTargetObject_uses_the_provider_of_each_scoped_execution()
    {
        var firstDependency = new TestDependency("first");
        var secondDependency = new TestDependency("second");
        var firstProvider = CreateProvider(firstDependency);
        var secondProvider = CreateProvider(secondDependency);
        var job = CreateJob<ScopedDependencyTarget>(null, TargetObjectLifetime.Scoped, nameof(ScopedDependencyTarget.GetDependency));
        using var cache = new JobTargetObjectCacheService(Mock.Of<IServiceProvider>());

        var firstTarget = (ScopedDependencyTarget)cache.GetTargetObject(job, firstProvider.Object)!;
        var secondTarget = (ScopedDependencyTarget)cache.GetTargetObject(job, secondProvider.Object)!;

        Assert.That(firstTarget.Dependency, Is.SameAs(firstDependency));
        Assert.That(secondTarget.Dependency, Is.SameAs(secondDependency));
        cache.ReleaseTargetObject(job, firstTarget);
        cache.ReleaseTargetObject(job, secondTarget);
    }

    [Test]
    public void GetTargetObject_injects_the_global_feature_into_the_constructor()
    {
        var options = new CacheFeatureOptions(7);
        var globalFeatures = new Dictionary<object, object?> { [typeof(CacheFeatureOptions)] = options };
        var job = CreateJob<FeatureConstructorTarget>(null, TargetObjectLifetime.Scoped, nameof(FeatureConstructorTarget.GetFeature));
        using var cache = new JobTargetObjectCacheService(Mock.Of<IServiceProvider>(), globalFeatures);

        var target = (FeatureConstructorTarget)cache.GetTargetObject(job, Mock.Of<IServiceProvider>())!;

        Assert.That(target.Feature.Feature, Is.SameAs(options));
        cache.ReleaseTargetObject(job, target);
    }

    [Test]
    public void GetTargetObject_creates_the_target_with_an_empty_feature_when_no_global_feature_is_attached()
    {
        var job = CreateJob<FeatureConstructorTarget>(null, TargetObjectLifetime.Scoped, nameof(FeatureConstructorTarget.GetFeature));
        using var cache = new JobTargetObjectCacheService(Mock.Of<IServiceProvider>());

        var target = (FeatureConstructorTarget)cache.GetTargetObject(job, Mock.Of<IServiceProvider>())!;

        Assert.That(target.Feature, Is.Not.Null);
        Assert.That(target.Feature.Feature, Is.Null);
        cache.ReleaseTargetObject(job, target);
    }

    private static Job CreateJob<TTarget>(object? targetObject, TargetObjectLifetime lifetime, string methodName)
    {
        return new Job(
            "job-1",
            targetObject,
            typeof(TTarget).GetMethod(methodName)!,
            lifetime);
    }

    private static Mock<IServiceProvider> CreateProvider(TestDependency dependency)
    {
        var provider = new Mock<IServiceProvider>();
        provider.Setup(item => item.GetService(typeof(TestDependency))).Returns(dependency);
        return provider;
    }

    private sealed class DisposableTarget : IDisposable
    {
        public int DisposeCount { get; private set; }

        public string GetValue() => "value";

        public void Dispose()
        {
            DisposeCount++;
        }
    }

    private static class StaticTarget
    {
        public static void Run()
        {
        }
    }

    private sealed class MissingDependencyTarget
    {
        public MissingDependencyTarget(IMissingDependency dependency)
        {
        }

        public string GetValue() => "value";
    }

    private sealed class ScopedDependencyTarget
    {
        public ScopedDependencyTarget(TestDependency dependency)
        {
            Dependency = dependency;
        }

        public TestDependency Dependency { get; }

        public TestDependency GetDependency() => Dependency;
    }

    private sealed class FeatureConstructorTarget
    {
        public FeatureConstructorTarget(IFeature<CacheFeatureOptions> feature)
        {
            Feature = feature;
        }

        public IFeature<CacheFeatureOptions> Feature { get; }

        public IFeature<CacheFeatureOptions> GetFeature() => Feature;
    }

    private sealed record CacheFeatureOptions(int Days);

    private sealed record TestDependency(string Value);

    private interface IMissingDependency
    {
    }
}