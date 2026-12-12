namespace Invokable.Conditions;

/// <summary>Exposes registered condition groups for read-only diagnostics.</summary>
public interface IExecutionConditionCatalog
{
    /// <summary>Gets the condition groups evaluated by the condition service.</summary>
    IReadOnlyCollection<IExecutionConditionGroup> ConditionGroups { get; }
}
