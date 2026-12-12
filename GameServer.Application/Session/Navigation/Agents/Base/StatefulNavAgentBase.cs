using GameServer.Application.Session.Navigation.Agents.Context.Base;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Domain.Services.Navigation.Agent.Base
{
    public abstract class StatefulNavAgentBase<TContext> : INavigationAgent<TContext> where TContext : INavAgentContext
    {
        public abstract void Update(ref TContext context);
    }
}
