using Invokable.Configuration;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Invokable.Service;

public interface IJobService
{
    IJob Add(JobDescription jobDescription);

    IJob Add<T>(Func<T, Delegate> targetDelegate, Action<IJobDescriptionBuilder>? configure = null);

    IJob Add(Delegate targetDelegate, Action<IJobDescriptionBuilder>? configure = null);

    IJob Add<T>(Expression<Func<T, Delegate>> targetDelegate, Action<IJobDescriptionBuilder>? configure = null);

    IJobTask Execute(IJob job);

    Task<IJobTask> ExecuteAsync(IJob job, CancellationToken cancellationToken = default);
}