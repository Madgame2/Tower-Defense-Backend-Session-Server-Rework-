using GameServer.Application.Session.Navigation.Agents.Context.Base;
using GameServer.Navigation.Agent.Tools.AgentProcessor.Context;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Domain.Services.Navigation.Agent.Base
{
    public abstract class StatelessNavAgentBase<TContext>:INavigationAgent<TContext> where TContext : INavAgentContext
    {
        public abstract void SetDestenitionPoint(ref TContext agnetContext, Vector3 destinationPoint);

        public abstract void Update(ref TContext navAgentContext);

    }
}
