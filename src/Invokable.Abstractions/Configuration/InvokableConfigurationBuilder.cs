using Invokable.Conditions;
using Invokable.Exceptions;
using Invokable.Factory;
using Invokable.Pipeline;
using Invokable.Service;
using Invokable.Module;
using Invokable.Observability;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reflection;
using System.Text;

namespace Invokable.Configuration;

public class InvokableConfigurationBuilder : IInvokableConfigurationBuilder
{
    private readonly IServiceCollection services;

    public InvokableConfigurationBuilder(IServiceCollection services)
    {
        this.services = services;
    }

    public IInvokableConfigurationBuilder AddJob(JobDescription jobDescription)
    {
        services.Configure<IJobService>(jobService => jobService.Add(jobDescription));

        return this;
    }

    public IInvokableConfigurationBuilder AddJob<T>(Func<T, Delegate> targetDelegate, Action<IJobDescriptionBuilder>? configure = null)
    {
        services.Configure<IJobService>(jobService => jobService.Add<T>(targetDelegate, configure));

        return this;
    }

    public IInvokableConfigurationBuilder AddJob(Delegate targetDelegate, Action<IJobDescriptionBuilder>? configure = null)
    {
        services.Configure<IJobService>(jobService => jobService.Add(targetDelegate, configure));

        return this;
    }

    public IInvokableConfigurationBuilder AddJob<T>(Expression<Func<T, Delegate>> targetDelegate, Action<IJobDescriptionBuilder>? configure = null)
    {
        services.Configure<IJobService>(jobService => jobService.Add<T>(targetDelegate, configure));

        return this;
    }

    public IInvokableConfigurationBuilder AddExecutionCondition<TExecutionCondition>()
        where TExecutionCondition : class, IExecutionCondition
    {
        services.AddSingleton<IExecutionCondition, TExecutionCondition>();

        return this;
    }

    public IInvokableConfigurationBuilder AddExecutionConditionGroup<TExecutionConditionGroup>()
        where TExecutionConditionGroup : class, IExecutionConditionGroup
    {
        services.AddSingleton<IExecutionConditionGroup, TExecutionConditionGroup>();

        return this;
    }

    public IInvokableConfigurationBuilder AddExecutionMiddleware<TMiddleware>()
        where TMiddleware : class, IExecutionMiddleware
    {
        services.AddSingleton<IExecutionMiddleware, TMiddleware>();

        return this;
    }

    public IInvokableConfigurationBuilder AddJobFeatureFactory<T>()
        where T : class, IJobFeatureFactory
    {
        services.AddSingleton<IJobFeatureFactory, T>();
        return this;
    }

    public IInvokableConfigurationBuilder AddEventHandler<TEvent, THandler>()
        where TEvent : IInvokableEvent
        where THandler : class, IInvokableEventHandler<TEvent>
    {
        services.AddSingleton<IInvokableEventHandler<TEvent>, THandler>();
        services.AddSingleton(new InvokableEventHandlerDescriptor(typeof(TEvent), typeof(THandler)));
        return this;
    }

    public IInvokableConfigurationBuilder AddInvokableModule<TModule>()
        where TModule : class, IInvokableModule, new()
    {
        var module = new TModule();

        try
        {
            module.ConfigureServices(services);
            module.Configure(this);
        }
        catch (Exception exception) when (exception is not InvokableConfigurationException)
        {
            throw new InvokableConfigurationException($"Invokable module '{module.Name}' could not be configured.", exception);
        }

        services.AddSingleton(module);
        services.AddSingleton(new InvokableModuleRegistration(module));

        return this;
    }
}