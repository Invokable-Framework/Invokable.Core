using Invokable.Conditions;
using Invokable.Observability;
using Invokable.Pipeline;
using Invokable.Service;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Invokable.Test.Service;

public class ServiceDiagnosticsTests
{
    [Test]
    public void Event_publisher_exposes_registered_handler_descriptors()
    {
        var descriptor = new InvokableEventHandlerDescriptor(typeof(TestEvent), typeof(TestHandler));
        var publisher = new InvokableEventPublisher(
            Mock.Of<IServiceProvider>(),
            NullLogger<InvokableEventPublisher>.Instance,
            new[] { descriptor });

        var catalog = (IInvokableEventCatalog)publisher;

        Assert.That(catalog.EventHandlers, Has.One.SameAs(descriptor));
    }

    [Test]
    public void Pipeline_service_exposes_ordered_middleware_types()
    {
        var service = new JobExecutionPipelineService(
            NullLogger<JobExecutionPipelineService>.Instance,
            new IExecutionMiddleware[] { new FirstMiddleware(), new SecondMiddleware() });

        var catalog = (IExecutionPipelineCatalog)service;

        Assert.That(catalog.MiddlewareTypes, Is.EqualTo(new[] { typeof(FirstMiddleware), typeof(SecondMiddleware) }));
    }

    [Test]
    public void Condition_service_exposes_condition_groups()
    {
        var group = Mock.Of<IExecutionConditionGroup>();
        var service = new JobExecutionConditionService(
            NullLogger<JobExecutionConditionService>.Instance,
            new[] { group });

        var catalog = (IExecutionConditionCatalog)service;

        Assert.That(catalog.ConditionGroups, Has.One.SameAs(group));
    }

    private sealed record TestEvent : IInvokableEvent;

    private sealed class TestHandler : IInvokableEventHandler<TestEvent>
    {
        public Task HandleAsync(TestEvent @event, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FirstMiddleware : IExecutionMiddleware
    {
        public Task InvokeAsync(IExecutionPipelineContext context, AsyncExecutionDelegate next) => next();
    }

    private sealed class SecondMiddleware : IExecutionMiddleware
    {
        public Task InvokeAsync(IExecutionPipelineContext context, AsyncExecutionDelegate next) => next();
    }
}
