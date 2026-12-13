using System;

namespace Invokable.Pipeline
{
    /// <summary>Default context passed to execution middleware.</summary>
    public class ExecutionPipelineContext : IExecutionPipelineContext
    {
        /// <summary>Creates a pipeline context for an execution.</summary>
        /// <param name="context">The job execution context whose items are shared with middleware.</param>
        public ExecutionPipelineContext(IJobExecutionContext context)
        {
            ExecutionContext = context;
        }

        /// <inheritdoc />
        public IJobExecutionContext ExecutionContext { get; }

        /// <summary>Gets shared per-execution items.</summary>
        /// <returns>The item dictionary owned by the underlying job context.</returns>
        public Dictionary<object, object> Items { get { return ExecutionContext.Items; } }

        /// <inheritdoc />
        public bool IsStopped { get; private set; }

        /// <inheritdoc />
        public string? StopMessage { get; private set; }

        /// <inheritdoc />
        /// <param name="message">A non-empty reason for stopping the pipeline.</param>
        public void Stop(string message)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(message);

            IsStopped = true;
            StopMessage = message;
        }
    }
}
