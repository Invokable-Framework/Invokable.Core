using Invokable.Configuration;
using Invokable.Exceptions;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.Concurrent;

namespace Invokable.Service;

/// <summary>Creates and caches target objects according to each job's configured lifetime.</summary>
/// <remarks>Explicit target objects are returned unchanged and remain owned by the caller.</remarks>
public sealed class JobTargetObjectCacheService : IJobTargetObjectCacheService, IDisposable
{
    private readonly ConcurrentDictionary<string, Lazy<object>> singletonInstances = new();
    private readonly IServiceProvider rootServiceProvider;

    /// <summary>Creates a target-object cache.</summary>
    /// <param name="rootServiceProvider">The root provider used for singleton target creation.</param>
    public JobTargetObjectCacheService(IServiceProvider rootServiceProvider)
    {
        this.rootServiceProvider = rootServiceProvider ?? throw new ArgumentNullException(nameof(rootServiceProvider));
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

    private static object CreateTargetObject(IJob job, IServiceProvider serviceProvider)
    {
        var targetType = job.TargetMethod.DeclaringType;
        if (targetType is null || targetType.IsInterface || targetType.IsAbstract)
        {
            var reason = new InvalidOperationException($"Target object for job '{job.Name}' does not declare a concrete target type.");
            throw new TargetObjectCreationException(targetType ?? typeof(object), job.Name, reason);
        }

        try
        {
            return ActivatorUtilities.CreateInstance(serviceProvider, targetType);
        }
        catch (Exception exception)
        {
            throw new TargetObjectCreationException(targetType, job.Name, exception);
        }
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