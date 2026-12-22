using Invokable.Configuration;
using Invokable.Factory;
using Invokable.Service;
using Invokable.Storages;
using Invokable.Storages.Records;
using Microsoft.Extensions.Logging;
using Moq;
using System;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Test.Service;

public class JobServiceOrphanedDefinitionTests
{
    [Test]
    public async Task ReadOrphanedDefinitions_lists_the_definitions_the_service_does_not_know()
    {
        var store = new Mock<IJobDefinitionStore>();
        store
            .Setup(item => item.ReadAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new JobDefinitionRecord("echo", "Echo", true),
                new JobDefinitionRecord("gone", "Gone", true, DateTime.UtcNow.AddHours(-1))
            });
        var service = CreateService(store.Object, out _);
        RegisterEchoJob(service);

        var orphaned = await service.ReadOrphanedDefinitionsAsync();

        Assert.That(orphaned.Select(definition => definition.JobId), Is.EquivalentTo(new[] { "gone" }));
        Assert.That(orphaned.Single().Name, Is.EqualTo("Gone"));
        Assert.That(orphaned.Single().LastSeenAt, Is.Not.Null);
    }

    [Test]
    public async Task ReadOrphanedDefinitions_without_store_returns_an_empty_collection()
    {
        var service = CreateService(null, out _);

        var orphaned = await service.ReadOrphanedDefinitionsAsync();

        Assert.That(orphaned, Is.Empty);
    }

    [Test]
    public async Task RemoveOrphanedDefinition_removes_a_definition_the_service_does_not_know()
    {
        var store = new Mock<IJobDefinitionStore>();
        store
            .Setup(item => item.ReadAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new JobDefinitionRecord("gone", "Gone", true, DateTime.UtcNow.AddHours(-1)) });
        var service = CreateService(store.Object, out _);

        var result = await service.RemoveOrphanedDefinitionAsync("gone");

        Assert.That(result, Is.EqualTo(JobDefinitionRemoval.Removed));
        store.Verify(item => item.RemoveAsync("gone", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task RemoveOrphanedDefinition_rejects_definitions_of_registered_jobs()
    {
        var store = new Mock<IJobDefinitionStore>();
        store
            .Setup(item => item.ReadAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new JobDefinitionRecord("echo", "Echo", true) });
        var service = CreateService(store.Object, out _);
        RegisterEchoJob(service);

        var result = await service.RemoveOrphanedDefinitionAsync("echo");

        Assert.That(result, Is.EqualTo(JobDefinitionRemoval.StillRegistered));
        store.Verify(item => item.RemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task RemoveOrphanedDefinition_reports_NotFound_for_unknown_definitions()
    {
        var store = new Mock<IJobDefinitionStore>();
        store
            .Setup(item => item.ReadAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<JobDefinitionRecord>());
        var service = CreateService(store.Object, out _);

        var result = await service.RemoveOrphanedDefinitionAsync("unknown");

        Assert.That(result, Is.EqualTo(JobDefinitionRemoval.NotFound));
        store.Verify(item => item.RemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task RemoveOrphanedDefinition_reports_NotFound_without_store()
    {
        var service = CreateService(null, out _);

        var result = await service.RemoveOrphanedDefinitionAsync("any-job");

        Assert.That(result, Is.EqualTo(JobDefinitionRemoval.NotFound));
    }

    private static JobService CreateService(IJobDefinitionStore? definitionStore, out Mock<IJobFactory> factory)
    {
        var job = new Mock<IJob>();
        job.Setup(item => item.Id).Returns("echo");

        factory = new Mock<IJobFactory>();
        factory.Setup(item => item.CreateJob(It.IsAny<JobDescription>())).Returns(job.Object);

        return new JobService(
            Mock.Of<ILogger<JobService>>(),
            factory.Object,
            Mock.Of<IJobTaskService>(),
            definitionStore: definitionStore);
    }

    private static void RegisterEchoJob(JobService service)
    {
        Expression<Func<TestTarget, Delegate>> targetExpression = target => target.Run;
        service.Add("echo", targetExpression);
    }

    private sealed class TestTarget
    {
        public void Run()
        {
        }
    }
}
