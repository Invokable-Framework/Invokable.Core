namespace Invokable.Service;

/// <summary>The outcome of an orphaned-definition removal.</summary>
public enum JobDefinitionRemoval
{
    /// <summary>The orphaned definition was removed.</summary>
    Removed,
    /// <summary>No persisted definition exists for the identifier — including the case that the application has no definition store.</summary>
    NotFound,
    /// <summary>The definition still belongs to a registered job; only definitions the service does not know can be removed.</summary>
    StillRegistered
}
