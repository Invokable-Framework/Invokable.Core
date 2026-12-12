using System;
using System.Collections.Generic;
using System.Text;

namespace Invokable;

public interface IJobTask
{
    JobTaskStatus Status { get; }

    object? Result { get; }
}
