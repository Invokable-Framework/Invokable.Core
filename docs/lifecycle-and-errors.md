# Cancellation, lifetimes, and errors

## Cancellation sources

`ExecuteAsync` accepts a caller-provided `CancellationToken`. When an `IHostApplicationLifetime` is available, `ApplicationStopping` is linked to that token so application shutdown can stop active work as well.

A target method can accept `CancellationToken` as a parameter and will receive the effective linked token. The effective token is also exposed on the job task handle through `IJobTask.CancellationToken`. Methods that do not accept a token can still be cancelled before invocation and after awaited asynchronous work, but synchronous code cannot be interrupted by the library while it is running.

A configured timeout cancels the effective token as well; timed-out executions are recorded as `TimedOut` instead of `Cancelled`.

## Cancelling a running execution

A running execution can be cancelled through its handle. `IJobTask.Cancel()` requests cancellation and returns whether it was requested; `IJobTask.CancelWait()` cancels and waits for the final state. `IJobTaskService` offers the same operations as `Cancel(jobTask)` and `CancelWait(jobTask)`. A job task that already finished rejects further cancellation requests.

## Disposal

Execution scopes are created for each job execution. Scoped target objects are released after their invocation. Singleton target objects are reused for the corresponding job and released when the target-object cache is disposed.

Explicit target objects are never disposed by the cache because ownership remains with the caller.

## Exception types

Invokable.Core defines a small exception hierarchy:

- `InvokableException` is the common base type;
- `InvokableConfigurationException` represents configuration and module failures;
- `JobParameterResolutionException` identifies an unresolved required method parameter;
- `TargetObjectCreationException` identifies target-object construction failures;
- `JobNotFoundException` identifies a job lookup for an identifier that is not registered;
- `JobTaskNotFoundException` identifies a job-task lookup for an identifier that is not recorded;
- `JobArgumentMismatchException` identifies an argument that does not match a parameter of the target method.

Execution failures are reflected in the returned task's `Failed` status. The original exception is retained where the exception contract supports it, and the original failure is also written to the logger.

## Status outcomes

- `Completed`: the target invocation finished successfully;
- `Skipped`: conditions or concurrency limits prevented execution;
- `Cancelled`: cancellation stopped execution;
- `TimedOut`: the execution exceeded its configured timeout;
- `Failed`: an exception prevented successful completion.
