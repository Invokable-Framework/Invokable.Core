namespace Invokable.Service;

public interface IJobTargetObjectCacheService
{
    object? GetTargetObject(IJob job, IServiceProvider serviceProvider);

    void ReleaseTargetObject(IJob job, object? targetObject);
}