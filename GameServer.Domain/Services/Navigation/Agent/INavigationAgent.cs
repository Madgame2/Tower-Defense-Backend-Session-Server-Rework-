using GameServer.Application.Session.Navigation.Agents.Context.Base;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Domain.Services.Navigation.Agent
{
    public interface INavigationAgent
    {
    }

    public interface INavigationAgent<TContext> : INavigationAgent
        where TContext : INavAgentContext
    {
        void Update(ref TContext context);
    }
}
