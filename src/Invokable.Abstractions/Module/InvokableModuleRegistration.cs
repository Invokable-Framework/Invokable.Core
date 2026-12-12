namespace Invokable.Module;

public sealed class InvokableModuleRegistration
{
    public InvokableModuleRegistration(IInvokableModule module)
    {
        Module = module ?? throw new ArgumentNullException(nameof(module));
    }

    public IInvokableModule Module { get; }
}
