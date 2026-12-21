namespace Invokable.Conditions
{
    /// <summary>The readiness a condition reported for an execution.</summary>
    public enum ExecutionConditionStatus
    {
        /// <summary>The condition is satisfied; the execution may proceed.</summary>
        Ready,

        /// <summary>The condition is not satisfied; the execution is skipped.</summary>
        NotReady
    }
}
