using System;
using System.Collections.Generic;
using System.Text;

namespace Invokable;

public interface IJobTask
{
    Guid JobTaskId { get; }

    IJob Job { get; }

    DateTime SignalDate { get; }

    DateTime? StartDate { get; }

    DateTime? EndDate { get; }

    TimeSpan? ExecutionDuration { get; }

    TimeSpan? TotalDuration { get; }

    JobTaskStatus Status { get; }

    object? Result { get; }
}
