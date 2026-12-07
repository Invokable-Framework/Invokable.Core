using System;

namespace Invokable.Pipeline
{
    public class ExecutionPipelineContext : IExecutionPipelineContext
    {
        public ExecutionPipelineContext(IJobExecutionContext context)
        {
            Context = context;
        }

        public IJobExecutionContext Context { get; }

        public bool IsStopped { get; private set; }

        public string? StopMessage { get; private set; }

        public void Stop(string message)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(message);

            IsStopped = true;
            StopMessage = message;
        }
    }
}
