# Core concepts

Invokable.Core separates a reusable job definition from one concrete execution of that job.

## Job

`IJob` describes what should be called:

- `Id` identifies the job configuration;
- `Name` is the human-readable name used by diagnostics and logging;
- `TargetObject` is an optional explicitly supplied instance;
- `TargetMethod` is the reflected method that will be invoked;
- `TargetObjectLifetime` controls automatically created target objects.

A job definition can be executed more than once. Each execution receives its own `IJobTask`.

Registered jobs can be read back through `IJobService`: `Read` returns the job for an identifier and throws `JobNotFoundException` when it is not registered, `Find` returns `null` instead, `ReadAll` returns a snapshot of every registered job, and `Remove` unregisters a job.

## Job task

`IJobTask` represents one execution. Its `JobTaskId` is a new `Guid` for every execution and is the primary correlation value for logs and events.

The task exposes these timestamps, all in UTC:

- `SignalDate`: when execution was requested;
- `StartDate`: when execution passed the initial cancellation check and began;
- `EndDate`: when execution finished, including failure, cancellation, and skipping;
- `ExecutionDuration`: time from start to end;
- `TotalDuration`: time from signal to end.

`StartDate` and `ExecutionDuration` remain unset when cancellation happens before execution starts. `EndDate` and `TotalDuration` are still available.

The final `Status` is represented by `JobTaskStatus`. The possible status values are `Pending`, `Running`, `Completed`, `Failed`, `Skipped`, `Cancelled`, and `TimedOut`. A target-method return value is available through `Result`. Every task also keeps a journal of the log entries created during its execution (`Timestamp`, `Level`, `Message`); the logger of the execution is available through the context and as an `ILogger` parameter. A running execution can carry progress information: the target method sets `State` through the context, and it is readable on the task at any time — for example for dashboards.

`ExecuteAsync` signals an execution and returns immediately with the job task handle. The handle is updated live while the execution runs in the background: its `Task` property completes when the lifecycle has finished, and its `CancellationToken` is the token the execution runs under. Its `Arguments` dictionary contains the effective argument values of the execution — the default arguments of the job merged with the explicit arguments of the signal.

A running execution can be cancelled through the job task service: `Cancel(jobTask)` requests cancellation and returns whether it was requested, and `CancelWait(jobTask)` cancels and waits for the final state. A job task that already finished rejects further cancellation requests.

## Recorded job tasks

`IJobTaskService` records every job task at signal time and keeps it updated live while the execution runs. Failed, cancelled, and skipped executions are recorded as well. The recordings can be queried for diagnostics and status views:

- `ReadTask(jobTaskId)` returns one recorded task and throws `JobTaskNotFoundException` when the identifier is unknown;
- `FindTask(jobTaskId)` returns one recorded task or `null`;
- `ReadTasks(job)` returns the tasks recorded for one job;
- `ReadAllTasks()` returns every recorded task.

## Execution context

`IJobExecutionContext` is available to target-method parameters and extension components. It provides:

- the current `JobTask`;
- the scoped `IServiceProvider` used for the execution;
- the execution `SignalDate`;
- the job logger and a settable `State` for progress information;
- an `Items` dictionary for sharing data during the execution.

The context is intentionally scoped to one execution. It is not a global state container.
