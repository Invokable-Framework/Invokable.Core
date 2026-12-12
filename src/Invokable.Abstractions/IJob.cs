using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Invokable.Configuration;

namespace Invokable
{
    public interface IJob
    {
        string Id { get; }

        object? TargetObject { get; }

        TargetObjectLifetime TargetObjectLifetime { get; }

        MethodInfo TargetMethod { get; }

        string Name { get; }
    }
}