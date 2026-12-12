namespace Invokable.Conditions
{
    /// <summary>Contains the result of evaluating execution conditions.</summary>
    public sealed record ExecutionConditionResult(ExecutionConditionStatus Status, string Message)
    {
        /// <summary>Represents a result that allows execution.</summary>
        public readonly static ExecutionConditionResult Ready = new ExecutionConditionResult(ExecutionConditionStatus.Ready, "Ready");

        /// <summary>Represents a result that prevents execution.</summary>
        public readonly static ExecutionConditionResult NotReady = new ExecutionConditionResult(ExecutionConditionStatus.NotReady, "Not Ready");

        /// <summary>Gets whether execution is allowed.</summary>
        public bool CanExecute { get; } = Status == ExecutionConditionStatus.Ready;
    }
}
