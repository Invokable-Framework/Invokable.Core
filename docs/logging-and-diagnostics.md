# Logging and diagnostics

Invokable.Core uses `Microsoft.Extensions.Logging` and keeps normal information-level output deliberately small.

## Log levels

- `Information`: a job execution has started.
- `Debug`: conditions, condition groups, pipeline steps, target invocation, completion, and elapsed times.
- `Warning`: cancellation, a job skipped by conditions or concurrency limits, or a timed-out execution.
- `Error`: an execution, condition, target-object, or other unrecoverable failure.

Every execution creates a logging scope containing `JobTaskId` and `JobName`. Configure your normal application logging provider to include scope values in its output.

## Job logger and journal

Every job has its own logger. It records every entry — including start and end with the final status — in the journal of the job task, and forwards entries to a configured target. Three builder methods choose the target:

- `NullLogger()` (the default): journal only;
- `ApplicationLogger()`: journal plus the logging of the host application — the logger resolved from dependency injection (`ILoggerFactory`), using the job name as category;
- `UseLogger(ILogger logger)`: journal plus the supplied logger.

```csharp
jobs.Add("report", worker => worker.GenerateAsync)
	.ApplicationLogger();
```

The logger is available through the execution context and can be injected into the target method as `ILogger`:

```csharp
public async Task GenerateAsync(ILogger logger, CancellationToken cancellationToken)
{
	logger.LogInformation("Generating report...");
	...
}
```

Forwarded entries carry the correlation scope (`JobTaskId`, `JobName`). The journal service owns the journal of every task — it is the single place that records, publishes, and reads entries. The cached entries are readable at any time, including while the task is still running:

```csharp
var journalService = serviceProvider.GetRequiredService<IJobTaskJournalService>();

foreach (var entry in journalService.ReadEntries(jobTaskId))
{
	Console.WriteLine($"{entry.Timestamp:O} [{entry.Level}] {entry.Message}");
}
```The library measures condition and pipeline durations with `Stopwatch`. At `Debug` level it records:

- total condition-processing time;
- each condition-group duration;
- total pipeline time;
- each middleware-step duration.

A separate `Trace` level is not required for normal operation. `Debug` provides the useful execution story, while more verbose application-specific diagnostics can be added by extensions.

## Read-only catalogs

The following services expose the registrations used by the runtime:

- `IInvokableEventCatalog` lists event-handler descriptors;
- `IExecutionConditionCatalog` lists condition groups;
- `IExecutionPipelineCatalog` lists the ordered middleware types.

These contracts are read-only by design. They are intended for diagnostics, health views, and administrative tooling, not for changing the execution graph at runtime.

## Recorded job tasks

Job tasks are recorded by `IJobTaskService` at signal time — including currently running executions — and remain queryable for the process lifetime. The recordings complement the log output with a structured history of executions, including their status, timestamps, and result:

- `ReadTask(jobTaskId)` and `FindTask(jobTaskId)` look up a single execution by its `JobTaskId`; `ReadTask` throws `JobTaskNotFoundException` for an unknown identifier, `FindTask` returns `null`;
- `ReadTasks(job)` lists the executions of one job;
- `ReadAllTasks()` lists every recorded execution.

The recordings are kept in memory and grow with every execution. Applications that execute jobs frequently should treat the history as process-scoped diagnostics.
