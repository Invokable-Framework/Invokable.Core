using Invokable.Configuration;
using Invokable.Exceptions;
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