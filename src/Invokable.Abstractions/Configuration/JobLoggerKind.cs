namespace Invokable.Configuration
{
    /// <summary>Lists the logger kinds a job can use; every kind records into the journal of the job task.</summary>
    public enum JobLoggerKind
    {
        /// <summary>Logs only into the journal of the job task.</summary>
        Null,
        /// <summary>Logs into the journal and forwards to the logging of the host application.</summary>
        Application,
        /// <summary>Logs into the journal and forwards to a custom logger supplied through <c>UseLogger</c>.</summary>
        Custom
    }
}
