using System;
using System.Collections.Generic;
using System.Text;

namespace Invokable;

public interface IJobTask
{
    Guid JobTaskId { get; }

    IJob Job { get; }

    JobTaskStatus Status { get; }

    object? Result { get; }
}
