# Logging and diagnostics

Invokable.Core uses `Microsoft.Extensions.Logging` and keeps normal information-level output deliberately small.

## Log levels

- `Information`: a job execution has started.
- `Debug`: conditions, condition groups, pipeline steps, target invocation, completion, and elapsed times.
- `Warning`: cancellation or a job skipped by conditions.
- `Error`: an execution, condition, target-object, or other unrecoverable failure.

Every execution creates a logging scope containing `JobTaskId` and `JobName`. Configure your normal application logging provider to include scope values in its output.

The library measures condition and pipeline durations with `Stopwatch`. At `Debug` level it records:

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
