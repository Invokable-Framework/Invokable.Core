namespace Invokable.Conditions
{
    public sealed record ExecutionConditionResult(ExecutionConditionStatus Status, string Message)
    {
        public readonly static ExecutionConditionResult Ready = new ExecutionConditionResult(ExecutionConditionStatus.Ready, "Ready");

        public readonly static ExecutionConditionResult NotReady = new ExecutionConditionResult(ExecutionConditionStatus.NotReady, "Not Ready");

        public bool CanExecute { get; } = Status == ExecutionConditionStatus.Ready;
    }
}
