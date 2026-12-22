using System.Collections.Generic;

namespace Invokable.Configuration.Module;

/// <summary>Provides access to explicitly registered modules.</summary>
public interface IInvokableModuleManager
{
    /// <summary>Gets the registered modules.</summary>
    IReadOnlyCollection<IInvokableModule> Modules { get; }
}