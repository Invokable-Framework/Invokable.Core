using System.Collections.Generic;

namespace Invokable.Module;

public interface IInvokableModuleManager
{
    IReadOnlyCollection<IInvokableModule> Modules { get; }
}