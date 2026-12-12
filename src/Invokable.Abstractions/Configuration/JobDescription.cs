using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

namespace Invokable.Configuration;

public sealed record JobDescription(string Id, object? TargetObject, MethodInfo TargetMethod)
{
    public string Id { get; internal set; } = Id;

    public string Name { get; internal set; } = Id;

    public TargetObjectLifetime TargetObjectLifetime { get; internal set; } = TargetObject is null ? TargetObjectLifetime.Scoped : TargetObjectLifetime.Singleton;

    public Dictionary<object, object?> Features { get; set; } = new Dictionary<object, object?>();
}
