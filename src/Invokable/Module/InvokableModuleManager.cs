using Invokable.Exceptions;
using Invokable.Module;

namespace Invokable;

/// <summary>Validates and exposes explicitly registered modules.</summary>
public sealed class InvokableModuleManager : IInvokableModuleManager
{
    /// <summary>Creates a module manager from module registrations.</summary>
    public InvokableModuleManager(IEnumerable<InvokableModuleRegistration> registrations)
    {
        ArgumentNullException.ThrowIfNull(registrations);

        var registeredModules = new Dictionary<string, IInvokableModule>(StringComparer.OrdinalIgnoreCase);

        foreach (var registration in registrations)
        {
            ArgumentNullException.ThrowIfNull(registration);

            var module = registration.Module;
            if (string.IsNullOrWhiteSpace(module.Name))
            {
                throw new InvokableConfigurationException("Invokable modules must have a non-empty name.");
            }

            if (!registeredModules.TryAdd(module.Name, module))
            {
                throw new InvokableConfigurationException($"Invokable module '{module.Name}' is already registered.");
            }
        }

        Modules = registeredModules.Values.ToArray();
    }

    /// <inheritdoc />
    public IReadOnlyCollection<IInvokableModule> Modules { get; }
}