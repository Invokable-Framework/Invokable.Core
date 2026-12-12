using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

namespace Invokable
{
    public sealed record Job(string Id, object? TargetObject, MethodInfo TargetMethod) : IJob
    {
        public string Name { get; internal set; } = Id;

        public IReadOnlyDictionary<object, object?> Features { get; internal set; } = new Dictionary<object, object?>();
    }
}
