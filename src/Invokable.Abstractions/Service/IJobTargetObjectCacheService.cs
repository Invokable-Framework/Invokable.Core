namespace Invokable.Service;

/// <summary>Creates, caches, and releases job target objects according to their configured lifetime.</summary>
public interface IJobTargetObjectCacheService
{
    /// <summary>Gets the target object for an execution.</summary>
    /// <param name="job">The job whose target object is required.</param>
    /// <param name="serviceProvider">The scoped provider used to construct scoped targets.</param>
    /// <returns>The explicit, static, scoped, or cached singleton target object.</returns>
    object? GetTargetObject(IJob job, IServiceProvider serviceProvider);

    /// <summary>Releases a target object after execution and disposes scoped instances when necessary.</summary>
    /// <param name="job">The job associated with the target object.</param>
    /// <param name="targetObject">The target object previously returned by the cache.</param>
    void ReleaseTargetObject(IJob job, object? targetObject);
}