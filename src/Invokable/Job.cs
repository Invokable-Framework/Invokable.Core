using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

namespace Invokable
{
    public class Job : IJob
    {
        public string Id { get; internal set; }
        public object? TargetObject { get; internal set; }
        public MethodInfo TargetMethod { get; internal set; }
    }
}
