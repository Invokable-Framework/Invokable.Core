using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

namespace Invokable
{
    public interface IJob
    {
        string Id { get; }

        object? TargetObject { get; }

        MethodInfo TargetMethod { get; }

        string Name { get; }
    }
}