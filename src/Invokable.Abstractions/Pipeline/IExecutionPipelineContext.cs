namespace Invokable.Pipeline
{
    public interface IExecutionPipelineContext
    {
        bool IsStopped { get; }

        string? StopMessage { get; }

        void Stop(string message);
    }
}