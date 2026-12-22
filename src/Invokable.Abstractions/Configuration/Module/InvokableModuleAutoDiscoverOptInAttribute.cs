using System;

namespace Invokable.Configuration.Module;

/// <summary>Marks an <see cref="IInvokableModule"/> as auto-discovered: the configuration builder applies every module carrying this attribute from the referenced assemblies, without an explicit <c>AddInvokableModule</c> call.</summary>
/// <remarks>The discovery runs at the end of <c>AddInvokable</c>; a module that was registered explicitly is applied exactly once. Modules without this attribute load only through an explicit <c>AddInvokableModule</c> call.</remarks>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class InvokableModuleAutoDiscoverOptInAttribute : Attribute
{
}
