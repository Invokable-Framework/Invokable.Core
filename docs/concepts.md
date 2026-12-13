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

The final `Status` is represented by `JobTaskStatus`. The possible status values are `Pending`, `Running`, `Completed`, `Failed`, `Skipped`, and `Cancelled`. A target-method return value is available through `Result`.

## Recorded job tasks

`IJobTaskService` records every executed job task after its execution finished. Failed, cancelled, and skipped executions are recorded as well. The recordings can be queried for diagnostics and status views:

- `ReadTask(jobTaskId)` returns one recorded task and throws `JobTaskNotFoundException` when the identifier is unknown;
- `FindTask(jobTaskId)` returns one recorded task or `null`;
- `ReadTasks(job)` returns the tasks recorded for one job;
- `ReadAllTasks()` returns every recorded task.

## Execution context

`IJobExecutionContext` is available to target-method parameters and extension components. It provides:

- the current `JobTask`;
- the scoped `IServiceProvider` used for the execution;
- the execution `SignalDate`;
- an `Items` dictionary for sharing data during the execution.

The context is intentionally scoped to one execution. It is not a global state container.
