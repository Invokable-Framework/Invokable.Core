using Invokable.Conditions;
using Invokable.Factory;
using Invokable.Pipeline;
using Invokable.Observability;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Invokable.Configuration.Module;

namespace Invokable.Configuration;

/// <summary>Default implementation that records Invokable registrations in an <see cref="IServiceCollection"/>.</summary>
/// <remarks>Configuration is applied by the dependency-injection container when the corresponding services are resolved.</remarks>
public class InvokableConfigurationBuilder : IInvokableConfigurationBuilder
{
    private readonly IServiceCollection services;
    private readonly Dictionary<object, object?> features = new Dictionary<object, object?>();
    private readonly HashSet<Type> appliedModules = new HashSet<Type>();
    private JobDescriptionCollection? jobDescriptionCollection;

    /// <summary>Gets the global feature descriptions attached to the builder.</summary>
    public IReadOnlyDictionary<object, object?> Features => features;

    /// <summary>Creates a configuration builder for the supplied service collection.</summary>
    /// <param name="services">The collection receiving Invokable registrations.</param>
    public InvokableConfigurationBuilder(IServiceCollection services)
    {
        this.services = services;
    }

    /// <inheritdoc />
    public IInvokableConfigurationBuilder AddFeature<TFeature>(TFeature feature)
    {
        features[typeof(TFeature)] = feature;
        return this;
    }

    /// <inheritdoc />
    /// <param name="configure">A callback that registers job descriptions in the supplied collection.</param>
    /// <returns>This builder instance.</returns>
    public IInvokableConfigurationBuilder ConfigureJobs(Action<JobDescriptionCollection> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        if (jobDescriptionCollection is null)
        {
            jobDescriptionCollection = new JobDescriptionCollection();
            services.AddSingleton(jobDescriptionCollection);
        }

        configure(jobDescriptionCollection);

        return this;
    }

    /// <inheritdoc />
    /// <param name="configure">An optional callback that configures the cache options; without a limit the cache is unlimited.</param>
    /// <returns>This builder instance.</returns>
    public IInvokableConfigurationBuilder ConfigureJobTaskCache(Action<JobTaskCacheOptions>? configure = null)
    {
        var options = new JobTaskCacheOptions();
        configure?.Invoke(options);

        services.AddSingleton(options);

        return this;
    }

    /// <inheritdoc />
    /// <typeparam name="TExecutionCondition">The condition implementation to register.</typeparam>
    /// <returns>This builder instance.</returns>
    public IInvokableConfigurationBuilder AddExecutionCondition<TExecutionCondition>()
        where TExecutionCondition : class, IExecutionCondition
    {
        services.AddSingleton<IExecutionCondition, TExecutionCondition>();

        return this;
    }

    /// <inheritdoc />
    /// <typeparam name="TExecutionConditionGroup">The condition-group implementation to register.</typeparam>
    /// <returns>This builder instance.</returns>
    public IInvokableConfigurationBuilder AddExecutionConditionGroup<TExecutionConditionGroup>()
        where TExecutionConditionGroup : class, IExecutionConditionGroup
    {
        services.AddSingleton<IExecutionConditionGroup, TExecutionConditionGroup>();

        return this;
    }

    /// <inheritdoc />
    /// <typeparam name="TMiddleware">The middleware implementation to register.</typeparam>
    /// <returns>This builder instance.</returns>
    public IInvokableConfigurationBuilder AddExecutionMiddleware<TMiddleware>()
        where TMiddleware : class, IExecutionMiddleware
    {
        services.AddSingleton<IExecutionMiddleware, TMiddleware>();

        return this;
    }

    /// <inheritdoc />
    /// <typeparam name="T">The feature-factory implementation to register.</typeparam>
    /// <returns>This builder instance.</returns>
    public IInvokableConfigurationBuilder AddJobFeatureFactory<T>()
        where T : class, IJobFeatureFactory
    {
        services.AddSingleton<IJobFeatureFactory, T>();
        return this;
    }

    /// <inheritdoc />
    /// <typeparam name="TEvent">The event type handled by the handler.</typeparam>
    /// <typeparam name="THandler">The handler implementation to register.</typeparam>
    /// <returns>This builder instance.</returns>
    public IInvokableConfigurationBuilder AddEventHandler<TEvent, THandler>()
        where TEvent : IInvokableEvent
        where THandler : class, IInvokableEventHandler<TEvent>
    {
        services.AddSingleton<IInvokableEventHandler<TEvent>, THandler>();
        services.AddSingleton(new InvokableEventHandlerDescriptor(typeof(TEvent), typeof(THandler)));
        return this;
    }

    /// <inheritdoc />
    public void ConfigureServices(Action<IServiceCollection> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        configure(services);
    }

    /// <inheritdoc />
    /// <typeparam name="TModule">The module type to instantiate and configure.</typeparam>
    /// <returns>This builder instance.</returns>
    /// <exception cref="Invokable.InvokableConfigurationException">Thrown when module configuration fails.</exception>
    public IInvokableConfigurationBuilder AddInvokableModule<TModule>()
        where TModule : class, IInvokableModule, new()
        => AddInvokableModule<TModule>(null);

    /// <inheritdoc />
    /// <typeparam name="TModule">The module type to instantiate and configure.</typeparam>
    /// <param name="configure">An optional callback that configures the module instance before the module is applied.</param>
    /// <returns>This builder instance.</returns>
    /// <exception cref="Invokable.InvokableConfigurationException">Thrown when module configuration fails.</exception>
    /// <remarks>A module type is applied at most once: a repeated registration — explicit or through the auto-discovery — is ignored, and the first application wins.</remarks>
    public IInvokableConfigurationBuilder AddInvokableModule<TModule>(Action<TModule>? configure)
        where TModule : class, IInvokableModule, new()
    {
        var module = new TModule();
        configure?.Invoke(module);
        ApplyModule(module);
        return this;
    }

    /// <summary>Discovers and applies the modules that opted in through the <see cref="InvokableModuleAutoDiscoverOptInAttribute"/>.</summary>
    /// <remarks>
    /// The scan covers the loaded assemblies and, recursively, the assemblies referenced by the entry assembly —
    /// a referenced but not yet loaded module assembly is found as well. Already applied modules are skipped.
    /// <c>AddInvokable</c> runs the discovery after the user configuration; the method stays public for hosts
    /// that drive the configuration builder directly.
    /// </remarks>
    public void DiscoverModules()
    {
        foreach (var moduleType in FindDiscoverableModules())
        {
            var module = (IInvokableModule)Activator.CreateInstance(moduleType)!;
            ApplyModule(module);
        }
    }

    private void ApplyModule(IInvokableModule module)
    {
        if (IsApplied(module.GetType()))
        {
            return;
        }

        try
        {
            module.ConfigureServices(services);
            module.Configure(this);
        }
        catch (Exception exception) when (exception is not InvokableConfigurationException)
        {
            throw new InvokableConfigurationException($"Invokable module '{module.Name}' could not be configured.", exception);
        }

        services.AddSingleton(module.GetType(), module);
        services.AddSingleton(new InvokableModuleRegistration(module));
        appliedModules.Add(module.GetType());
    }

    private bool IsApplied(Type moduleType)
    {
        if (appliedModules.Contains(moduleType))
        {
            return true;
        }

        // Another builder instance may have applied the module on the same service collection.
        return services.Any(descriptor =>
            descriptor.ServiceType == typeof(InvokableModuleRegistration)
            && descriptor.ImplementationInstance is InvokableModuleRegistration registration
            && registration.Module.GetType() == moduleType);
    }

    private static IEnumerable<Type> FindDiscoverableModules()
    {
        var moduleType = typeof(IInvokableModule);
        var attributeType = typeof(InvokableModuleAutoDiscoverOptInAttribute);

        foreach (var assembly in GetCandidateAssemblies())
        {
            Type[] types;
            try
            {
                types = assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException exception)
            {
                types = exception.Types.Where(type => type is not null).ToArray()!;
            }
            catch (Exception)
            {
                continue;
            }

            foreach (var type in types)
            {
                if (type.IsClass
                    && !type.IsAbstract
                    && !type.IsGenericTypeDefinition
                    && moduleType.IsAssignableFrom(type)
                    && type.GetConstructor(Type.EmptyTypes) is not null
                    && type.IsDefined(attributeType, inherit: false))
                {
                    yield return type;
                }
            }
        }
    }

    private static IEnumerable<Assembly> GetCandidateAssemblies()
    {
        var seen = new HashSet<Assembly>();

        // The loaded assemblies cover every package the application already touched; the entry assembly
        // reference walk reaches the packages that are referenced but not yet loaded.
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (seen.Add(assembly) && ReferencesInvokable(assembly))
            {
                yield return assembly;
            }
        }

        var entry = Assembly.GetEntryAssembly();
        if (entry is not null)
        {
            foreach (var assembly in EnumerateReferencedAssemblies(entry, seen))
            {
                if (ReferencesInvokable(assembly))
                {
                    yield return assembly;
                }
            }
        }
    }

    private static IEnumerable<Assembly> EnumerateReferencedAssemblies(Assembly root, HashSet<Assembly> seen)
    {
        foreach (var reference in root.GetReferencedAssemblies())
        {
            Assembly assembly;
            try
            {
                assembly = Assembly.Load(reference);
            }
            catch (Exception)
            {
                continue;
            }

            if (seen.Add(assembly))
            {
                yield return assembly;
                foreach (var nested in EnumerateReferencedAssemblies(assembly, seen))
                {
                    yield return nested;
                }
            }
        }
    }

    private static bool ReferencesInvokable(Assembly assembly)
    {
        // Every module assembly declares IInvokableModule directly, so it references the abstractions package.
        return assembly.GetName().Name == "Invokable.Abstractions"
            || assembly.GetReferencedAssemblies().Any(reference => reference.Name == "Invokable.Abstractions");
    }
}