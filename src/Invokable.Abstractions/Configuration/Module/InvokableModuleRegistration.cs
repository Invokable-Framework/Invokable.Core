namespace Invokable.Configuration.Module;

/// <summary>Associates a module instance with the service registration that owns it.</summary>
public sealed class InvokableModuleRegistration
{
    /// <summary>Creates a module registration.</summary>
    /// <param name="module">The module instance to expose through dependency injection.</param>
    public InvokableModuleRegistration(IInvokableModule module)
    {
        Module = module ?? throw new ArgumentNullException(nameof(module));
    }

    /// <summary>Gets the registered module instance.</summary>
    public IInvokableModule Module { get; }
}
