using Invokable.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.Concurrent;

namespace Invokable.Service;

public sealed class JobTargetObjectCacheService : IJobTargetObjectCacheService, IDisposable
{
    private readonly ConcurrentDictionary<string, Lazy<object>> singletonInstances = new();
    private readonly IServiceProvider rootServiceProvider;

    public JobTargetObjectCacheService(IServiceProvider rootServiceProvider)
    {
        this.rootServiceProvider = rootServiceProvider ?? throw new ArgumentNullException(nameof(rootServiceProvider));
    }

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

    public void ReleaseTargetObject(IJob job, object? targetObject)
    {
        ArgumentNullException.ThrowIfNull(job);

        if (targetObject is null || job.TargetObject is not null || job.TargetObjectLifetime == TargetObjectLifetime.Singleton)
        {
            return;
        }

        DisposeTargetObject(targetObject);
    }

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
            throw new InvalidOperationException($"Target object for job '{job.Name}' cannot be created because the target method does not declare a concrete target type.");
        }

        try
        {
            return ActivatorUtilities.CreateInstance(serviceProvider, targetType);
        }
        catch (Exception exception) when (exception is MissingMethodException or MemberAccessException or InvalidOperationException)
        {
            throw new InvalidOperationException($"Target object of type '{targetType.FullName}' for job '{job.Name}' could not be created from the service provider.", exception);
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