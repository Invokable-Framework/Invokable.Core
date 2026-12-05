using System;
using System.Collections.Generic;
using System.Text;

namespace Invokable
{
    public class JobExecutionContext : IJobExecutionContext
    {
        public JobTask JobTask { get; internal set; }
        public DateTime SignalDate { get; internal set; }
        public IServiceProvider ServiceProvider { get; internal set; }
    }
}
