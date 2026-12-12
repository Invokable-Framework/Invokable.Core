namespace Invokable.Conditions
{
    /// <summary>Provides condition state for one execution.</summary>
    public interface IExecutionConditionContext
    {
        /// <summary>Gets the underlying job execution context.</summary>
        IJobExecutionContext JobExecutionContext { get; }

        /// <summary>Gets the current condition result.</summary>
        ExecutionConditionResult Result { get; }

        /// <summary>Marks the execution as not ready with a human-readable reason.</summary>
        void SetNotReady(string reason);
    }
}
