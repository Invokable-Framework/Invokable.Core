using Invokable.Configuration;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Text;

namespace Invokable.Service;

public interface IJobService
{
    IJob Add(JobDescription jobDescription);

    IJob Add<T>(Func<T, Delegate> targetDelegate, Action<IJobDescriptionBuilder>? configure = null);

    IJob Add(Delegate targetDelegate, Action<IJobDescriptionBuilder>? configure = null);

    IJob Add<T>(Expression<Func<T, Delegate>> targetDelegate, Action<IJobDescriptionBuilder>? configure = null);
}