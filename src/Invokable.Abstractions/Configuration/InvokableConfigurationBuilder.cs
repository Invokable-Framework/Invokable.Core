using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Text;

namespace Invokable.Configuration;

public interface IInvokableConfigurationBuilder
{

}

public class InvokableConfigurationBuilder : IInvokableConfigurationBuilder
{
    private readonly IServiceCollection services;

    public InvokableConfigurationBuilder(IServiceCollection services)
    {
        this.services = services;
    }
}

