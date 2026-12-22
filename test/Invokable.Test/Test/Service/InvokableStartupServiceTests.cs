using Invokable.Configuration;
using Invokable.Factory;
using Invokable.Configuration.Module;
using Invokable.Storages;
using Invokable.Storages.Records;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using Invokable.Service;
namespace Invokable.Test.Service;

public class InvokableStartupServiceTests
{
    [Test]
    public async Task StartAsync_applies_the_persisted_definition_to_the_matching_job()
    {
        var store = new Mock<IJobDefinitionStore>();
        store
            .Setup(item => item.ReadAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new JobDefinitionRecord("job-1", "Renamed job", false) });
        var service = CreateService(out var jobService, out var collection, definitionStore: store.Object);
        RegisterJob(collection, jobService, "job-1");

        await service.StartAsync(CancellationToken.None);

        var job = (Job)jobService.ReadAll().Single();
        Assert.That(job.Name, Is.EqualTo("Renamed job"));
        Assert.That(job.Enabled, Is.False);
        store.Verify(item => item.UpsertAsync(
            It.Is<JobDefinitionRecord>(record => record.JobId == "job-1" && record.Name == "Renamed job" && !record.Enabled && record.LastSeenAt == null),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task StartAsync_restores_the_persisted_limits_over_the_code()
    {
        var store = new Mock<IJobDefinitionStore>();
        store
            .Setup(item => item.ReadAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new JobDefinitionRecord("job-1", "Renamed job", true, null, 3, 7) });
        var service = CreateService(out var jobService, out var collection, definitionStore: store.Object);
        RegisterJob(collection, jobService, "job-1");

        await service.StartAsync(CancellationToken.None);

        var job = (Job)jobService.ReadAll().Single();
        Assert.That(job.MaxConcurrency, Is.EqualTo(3));
        Assert.That(job.MaxQueueDepth, Is.EqualTo(7));
        store.Verify(item => item.UpsertAsync(
            It.Is<JobDefinitionRecord>(record => record.JobId == "job-1" && record.MaxConcurrency == 3 && record.MaxQueueDepth == 7 && record.LastSeenAt == null),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task StartAsync_bootstraps_the_definition_of_a_job_without_a_persisted_record()
    {
        var store = new Mock<IJobDefinitionStore>();
        store
            .Setup(item => item.ReadAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<JobDefinitionRecord>());
        var service = CreateService(out var jobService, out var collection, definitionStore: store.Object);
        RegisterJob(collection, jobService, "job-1");

        await service.StartAsync(CancellationToken.None);

        store.Verify(item => item.UpsertAsync(
            It.Is<JobDefinitionRecord>(record => record.JobId == "job-1" && record.MaxConcurrency == null && record.MaxQueueDepth == null),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task StartAsync_stamps_orphaned_definitions_once_without_deleting_them()
    {
        // A stateful mock: the upsert writes through, so the second start reads the stamped record.
        var persisted = new Dictionary<string, JobDefinitionRecord> { ["job-gone"] = new JobDefinitionRecord("job-gone", "Gone", true) };
        var store = new Mock<IJobDefinitionStore>();
        store
            .Setup(item => item.ReadAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => persisted.Values.ToArray());
        store
            .Setup(item => item.UpsertAsync(It.IsAny<JobDefinitionRecord>(), It.IsAny<CancellationToken>()))
            .Callback<JobDefinitionRecord, CancellationToken>((record, _) => persisted[record.JobId] = record)
            .Returns(Task.CompletedTask);
        var service = CreateService(out var jobService, out var collection, definitionStore: store.Object);
        RegisterJob(collection, jobService, "job-1");

        await service.StartAsync(CancellationToken.None);
        await service.StartAsync(CancellationToken.None);

        // The orphan carries exactly one stamp; the second start did not overwrite it:
        Assert.That(persisted["job-gone"].LastSeenAt, Is.Not.Null);
        store.Verify(item => item.RemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task StartAsync_restores_feature_values_from_the_store_over_the_code()
    {
        var featureKey = typeof(TestFeature).FullName!;
        var featureStore = new Mock<IJobFeatureStore>();
        featureStore
            .Setup(item => item.ReadForJobAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, string> { [featureKey] = """{"Message":"From DB"}""" });
        featureStore
            .Setup(item => item.ReadGlobalsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, string>());
        var service = CreateService(out var jobService, out var collection, featureStore: featureStore.Object);
        collection.Add((Func<string, string>)(message => message)).Id("job-1").AddFeature(new TestFeature("From code"));
        jobService.Add(collection.ReadAll().Single());

        await service.StartAsync(CancellationToken.None);

        var description = collection.ReadAll().Single();
        description.GetFeature<TestFeature>(out var feature);
        Assert.That(feature!.Message, Is.EqualTo("From DB"));
        featureStore.Verify(item => item.UpsertForJobAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task StartAsync_bootstraps_missing_feature_keys_into_the_store()
    {
        var featureKey = typeof(TestFeature).FullName!;
        var featureStore = new Mock<IJobFeatureStore>();
        featureStore
            .Setup(item => item.ReadForJobAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, string>());
        featureStore
            .Setup(item => item.ReadGlobalsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, string>());
        var service = CreateService(out var jobService, out var collection, featureStore: featureStore.Object);
        collection.Add((Func<string, string>)(message => message)).Id("job-1").AddFeature(new TestFeature("From code"));
        jobService.Add(collection.ReadAll().Single());

        await service.StartAsync(CancellationToken.None);

        var description = collection.ReadAll().Single();
        description.GetFeature<TestFeature>(out var feature);
        Assert.That(feature!.Message, Is.EqualTo("From code"));
        featureStore.Verify(item => item.UpsertForJobAsync("job-1", featureKey, """{"Message":"From code"}""", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task StartAsync_never_replaces_the_whole_feature_set_of_a_job()
    {
        var featureStore = new Mock<IJobFeatureStore>();
        featureStore
            .Setup(item => item.ReadForJobAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, string>());
        featureStore
            .Setup(item => item.ReadGlobalsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, string>());
        var service = CreateService(out var jobService, out var collection, featureStore: featureStore.Object);
        collection.Add((Func<string, string>)(message => message)).Id("job-1").AddFeature(new TestFeature("From code"));
        jobService.Add(collection.ReadAll().Single());
        // The registration itself persists the features once (Add behaviour) — the restore must not add a second replace:
        featureStore.Invocations.Clear();

        await service.StartAsync(CancellationToken.None);

        featureStore.Verify(item => item.ReplaceForJobAsync(It.IsAny<string>(), It.IsAny<IReadOnlyDictionary<string, string>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task StartAsync_restores_global_feature_values_from_the_store()
    {
        var featureKey = typeof(TestGlobalFeature).FullName!;
        var globalFeatures = new Dictionary<object, object?> { [typeof(TestGlobalFeature)] = new TestGlobalFeature(1) };
        var featureStore = new Mock<IJobFeatureStore>();
        featureStore
            .Setup(item => item.ReadForJobAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, string>());
        featureStore
            .Setup(item => item.ReadGlobalsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, string> { [featureKey] = """{"Days":42}""" });
        var service = CreateService(out var jobService, out var collection, featureStore: featureStore.Object, globalFeatures: globalFeatures);

        await service.StartAsync(CancellationToken.None);

        Assert.That(globalFeatures[typeof(TestGlobalFeature)], Is.TypeOf<TestGlobalFeature>());
        Assert.That(((TestGlobalFeature)globalFeatures[typeof(TestGlobalFeature)]!).Days, Is.EqualTo(42));
    }

    [Test]
    public async Task StartAsync_calls_ConfigureJob_for_every_job_and_hands_over_the_provider()
    {
        var module = new RecordingModule();
        var service = CreateService(out var jobService, out var collection, modules: new IInvokableModule[] { module });
        RegisterJob(collection, jobService, "job-1");
        RegisterJob(collection, jobService, "job-2");

        await service.StartAsync(CancellationToken.None);

        Assert.That(module.ConfiguredJobs.Select(job => job.Id), Is.EquivalentTo(new[] { "job-1", "job-2" }));
        Assert.That(module.ReceivedProvider, Is.Not.Null);
    }

    [Test]
    public async Task StartAsync_continues_when_a_module_throws()
    {
        var throwing = new ThrowingModule();
        var module = new RecordingModule();
        var service = CreateService(out var jobService, out var collection, modules: new IInvokableModule[] { throwing, module });
        RegisterJob(collection, jobService, "job-1");

        await service.StartAsync(CancellationToken.None);

        Assert.That(module.ConfiguredJobs.Select(job => job.Id), Is.EquivalentTo(new[] { "job-1" }));
    }

    [Test]
    public async Task Register_after_the_startup_invokes_the_module_callback()
    {
        var module = new RecordingModule();
        var service = CreateService(out var jobService, out var collection, modules: new IInvokableModule[] { module });
        RegisterJob(collection, jobService, "job-1");

        await service.StartAsync(CancellationToken.None);
        jobService.Add(new JobDescription("job-runtime", null, typeof(TestTarget).GetMethod(nameof(TestTarget.Run))!));

        Assert.That(module.ConfiguredJobs.Select(job => job.Id), Is.EquivalentTo(new[] { "job-1", "job-runtime" }));
    }

    private static InvokableStartupService CreateService(out JobService jobService, out JobDescriptionCollection collection, IJobDefinitionStore? definitionStore = null, IJobFeatureStore? featureStore = null, IInvokableModule[]? modules = null, Dictionary<object, object?>? globalFeatures = null)
    {
        collection = new JobDescriptionCollection();
        var factory = new JobFactory(NullLogger<JobFactory>.Instance, Array.Empty<IJobFeatureFactory>());
        var moduleManager = new InvokableModuleManager(modules?.Select(module => new InvokableModuleRegistration(module)) ?? Array.Empty<InvokableModuleRegistration>());

        var services = new ServiceCollection();
        JobService? jobServiceRef = null;
        services.AddSingleton<IJobService>(sp => jobServiceRef!);
        if (definitionStore is not null)
        {
            services.AddSingleton(definitionStore);
        }

        if (featureStore is not null)
        {
            services.AddSingleton(featureStore);
        }

        services.AddSingleton(collection);
        services.AddSingleton<IReadOnlyDictionary<object, object?>>(globalFeatures ?? new Dictionary<object, object?>());
        services.AddSingleton<IInvokableModuleManager>(moduleManager);
        services.AddSingleton<ILogger<InvokableStartupService>>(NullLogger<InvokableStartupService>.Instance);

        var provider = services.BuildServiceProvider();
        jobServiceRef = new JobService(
            NullLogger<JobService>.Instance,
            factory,
            Mock.Of<IJobTaskService>(),
            featureStore,
            definitionStore,
            moduleManager,
            provider);
        jobService = jobServiceRef;

        return new InvokableStartupService(provider);
    }

    private static void RegisterJob(JobDescriptionCollection collection, JobService jobService, string jobId)
    {
        collection.Add((Func<string, string>)(message => message)).Id(jobId);
        jobService.Add(collection.ReadAll().Single(description => description.Id == jobId));
    }

    private sealed class RecordingModule : IInvokableModule
    {
        public string Name => "Recording";

        public List<IJob> ConfiguredJobs { get; } = new();

        public IServiceProvider? ReceivedProvider { get; private set; }

        public void ConfigureServices(IServiceCollection services)
        {
        }

        public void Configure(IInvokableConfigurationBuilder builder)
        {
        }

        public void ConfigureJob(IServiceProvider serviceProvider, IJob job)
        {
            ReceivedProvider = serviceProvider;
            ConfiguredJobs.Add(job);
        }
    }

    private sealed class ThrowingModule : IInvokableModule
    {
        public string Name => "Throwing";

        public void ConfigureServices(IServiceCollection services)
        {
        }

        public void Configure(IInvokableConfigurationBuilder builder)
        {
        }

        public void ConfigureJob(IServiceProvider serviceProvider, IJob job) => throw new InvalidOperationException("module failure");
    }

    public sealed record TestFeature(string Message);

    public sealed record TestGlobalFeature(int Days);

    private sealed class TestTarget
    {
        public void Run()
        {
        }
    }
}
