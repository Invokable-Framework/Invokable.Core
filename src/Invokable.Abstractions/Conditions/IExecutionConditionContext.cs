namespace Invokable.Conditions
{
    public interface IExecutionConditionContext
    {
        IJobExecutionContext JobExecutionContext { get; }

        ExecutionConditionResult Result { get; }

        void SetNotReady(string reason);
    }
}
