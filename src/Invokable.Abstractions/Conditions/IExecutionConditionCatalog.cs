namespace Invokable.Conditions;

public interface IExecutionConditionCatalog
{
    IReadOnlyCollection<IExecutionConditionGroup> ConditionGroups { get; }
}
