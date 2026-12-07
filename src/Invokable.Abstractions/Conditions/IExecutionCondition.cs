namespace Invokable.Conditions
{
    public interface IExecutionCondition
    {
        void CheckCondition(IExecutionConditionContext jobExecutionContext);
    }
}
