using Invokable.Configuration;
using Invokable.Exceptions;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Reflection;

namespace Invokable.Service;

/// <summary>Creates and caches target objects according to each job's configured lifetime.</summary>
/// <remarks>Explicit target objects are returned unchanged and remain owned by the caller. Constructor parameters typed as <see cref="IFeature{TFeature}"/> are injected by Invokable itself with the global feature value of the configuration builder.</remarks>
public sealed class JobTargetObjectCacheService : IJobTargetObjectCacheService, IDisposable
{
    private readonly ConcurrentDictionary<string, Lazy<object>> singletonInstances = new();
    private readonly ConcurrentDictionary<Type, ConstructorInfo?> featureConstructors = new();
    private readonly IServiceProvider rootServiceProvider;
    private readonly IReadOnlyDictionary<object, object?> globalFeatures;

    /// <summary>Creates a target-object cache.</summary>
    /// <param name="rootServiceProvider">The root provider used for singleton target creation.</param>
    /// <param name="globalFeatures">The live feature dictionary of the configuration builder serving global feature values to constructor injection.</param>
    public JobTargetObjectCacheService(IServiceProvider rootServiceProvider, IReadOnlyDictionary<object, object?>? globalFeatures = null)
    {
        this.rootServiceProvider = rootServiceProvider ?? throw new ArgumentNullException(nameof(rootServiceProvider));
        this.globalFeatures = globalFeatures ?? new Dictionary<object, object?>();
    }

    /// <inheritdoc />
    /// <param name="job">The job whose target object is required.</param>
    /// <param name="serviceProvider">The execution-scoped provider used for scoped creation.</param>
    /// <returns>The explicit, static, scoped, or cached singleton target object.</returns>
    public object? GetTargetObject(IJob job, IServiceProvider serviceProvider)
    {
        ArgumentNullException.ThrowIfNull(job);
        ArgumentNullException.ThrowIfNull(serviceProvider);

        if (job.TargetObject is not null || job.TargetMethod.IsStatic)
        {
            return job.TargetObject;
        }

        if (job.TargetObjectLifetime == TargetObjectLifetime.Singleton)
        {
            return singletonInstances
                .GetOrAdd(job.Id, _ => new Lazy<object>(() => CreateTargetObject(job, rootServiceProvider), LazyThreadSafetyMode.ExecutionAndPublication))
                .Value;
        }

        return CreateTargetObject(job, serviceProvider);
    }

    /// <inheritdoc />
    /// <param name="job">The job whose target object was used.</param>
    /// <param name="targetObject">The object returned by <see cref="GetTargetObject(IJob, IServiceProvider)"/>.</param>
    public void ReleaseTargetObject(IJob job, object? targetObject)
    {
        ArgumentNullException.ThrowIfNull(job);

        if (targetObject is null || job.TargetObject is not null || job.TargetObjectLifetime == TargetObjectLifetime.Singleton)
        {
            return;
        }

        DisposeTargetObject(targetObject);
    }

    /// <summary>Disposes all cached singleton target objects and clears the cache.</summary>
    public void Dispose()
    {
        foreach (var instance in singletonInstances.Values)
        {
            if (instance.IsValueCreated)
            {
                DisposeTargetObject(instance.Value);
            }
        }

        singletonInstances.Clear();
    }

    private object CreateTargetObject(IJob job, IServiceProvider serviceProvider)
    {
        var targetType = job.TargetMethod.DeclaringType;
        if (targetType is null || targetType.IsInterface || targetType.IsAbstract)
        {
            var reason = new InvalidOperationException($"Target object for job '{job.Name}' does not declare a concrete target type.");
            throw new TargetObjectCreationException(targetType ?? typeof(object), job.Name, reason);
        }

        try
        {
            var featureConstructor = featureConstructors.GetOrAdd(targetType, GetFeatureConstructor);
            if (featureConstructor is null)
            {
                return ActivatorUtilities.CreateInstance(serviceProvider, targetType);
            }

            var featureArguments = new List<object>();
            foreach (var parameter in featureConstructor.GetParameters())
            {
                if (IsFeatureParameter(parameter.ParameterType))
                {
                    featureArguments.Add(CreateGlobalFeature(parameter.ParameterType));
                }
            }

            return ActivatorUtilities.CreateInstance(serviceProvider, targetType, featureArguments.ToArray());
        }
        catch (Exception exception)
        {
            throw new TargetObjectCreationException(targetType, job.Name, exception);
        }
    }

    private static ConstructorInfo? GetFeatureConstructor(Type targetType)
    {
        ConstructorInfo? best = null;
        foreach (var constructor in targetType.GetConstructors())
        {
            if (!HasFeatureParameter(constructor))
            {
                continue;
            }

            if (constructor.GetCustomAttribute<ActivatorUtilitiesConstructorAttribute>() is not null)
            {
                return constructor;
            }

            if (best is null || constructor.GetParameters().Length > best.GetParameters().Length)
            {
                best = constructor;
            }
        }

        return best;
    }

    private static bool HasFeatureParameter(ConstructorInfo constructor)
    {
        foreach (var parameter in constructor.GetParameters())
        {
            if (IsFeatureParameter(parameter.ParameterType))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsFeatureParameter(Type parameterType)
    {
        return parameterType is { IsGenericType: true }
            && parameterType.GetGenericTypeDefinition() == typeof(IFeature<>);
    }

    private object CreateGlobalFeature(Type parameterType)
    {
        var featureType = parameterType.GetGenericArguments()[0];
        var featureValue = globalFeatures.TryGetValue(featureType, out var stored) && featureType.IsInstanceOfType(stored)
            ? stored
            : null;

        return Activator.CreateInstance(typeof(InjectableFeature<>).MakeGenericType(featureType), featureValue)!;
    }

    private static void DisposeTargetObject(object targetObject)
    {
        switch (targetObject)
        {
            case IAsyncDisposable asyncDisposable:
                asyncDisposable.DisposeAsync().AsTask().GetAwaiter().GetResult();
                break;
            case IDisposable disposable:
                disposable.Dispose();
                break;
        }
    }
}
