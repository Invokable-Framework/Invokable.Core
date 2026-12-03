using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

namespace Invokable.Configuration;

public sealed record JobDescription(object? TargetObject, MethodInfo TargetMethod)
{
    public string Id { get; internal set; } = Guid.NewGuid().ToString();
}
