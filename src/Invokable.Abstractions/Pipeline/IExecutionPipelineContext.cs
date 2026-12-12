namespace Invokable.Pipeline
{
    /// <summary>Provides state used while a pipeline is executing.</summary>
    public interface IExecutionPipelineContext
    {
        /// <summary>Gets whether a middleware component stopped the pipeline.</summary>
        bool IsStopped { get; }

        /// <summary>Gets the reason supplied when the pipeline was stopped.</summary>
        string? StopMessage { get; }

        /// <summary>Stops the pipeline with the supplied message.</summary>
        void Stop(string message);
    }
}