# Testing

Invokable.Core is structured so that the execution pieces can be tested independently and together.

## Unit tests

Conditions, middleware, job factories, event publishers, target-object lifetimes, and execution services can be tested with focused doubles for the service provider and dependent services.

Useful assertions include:

- the final `JobTaskStatus`;
- the value stored in `Result`;
- whether a target method was invoked;
- cancellation propagation;
- disposal of scoped and singleton target objects;
- event publication;
- the presence and ordering of middleware;
- diagnostic catalog contents;
- job lookups through `Read`, `Find`, and `ReadAll`;
- recorded job tasks after execution;
- journal entries — start, end with status, and entries written by the target method through the injected `ILogger`;
- the `State` of a running execution;
- queue behaviour: a second execution stays `Pending` until the first finishes (`TaskLimit`/`Queueable`);
- `TimedOut` after a configured timeout;
- forwarded entries of a custom job logger.

## Integration tests

A full integration test can register `AddInvokable` on an `IServiceCollection`, add a module or extension, build the provider, resolve `IJobService`, and execute a real job. This verifies the wiring between dependency injection, configuration, conditions, middleware, events, and logging.

Keep integration tests focused on the public behavior of the assembled system. Unit tests remain the better place for detailed failure branches inside a single condition, middleware, or handler.

## Timing assertions

Execution timing is inherently variable. Tests should assert ordering and the presence of timestamps rather than exact durations. A completed task should have `SignalDate <= StartDate <= EndDate`, while a pre-start cancellation should leave `StartDate` unset.
