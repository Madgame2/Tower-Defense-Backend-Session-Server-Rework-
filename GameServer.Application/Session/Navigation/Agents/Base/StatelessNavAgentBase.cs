using GameServer.Application.Session.Navigation.Agents.Context.Base;
using GameServer.Navigation.Agent.Tools.AgentProcessor.Context;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Domain.Services.Navigation.Agent.Base
{
    public abstract class StatelessNavAgentBase:INavigationAgent
    {
        public abstract void SetDestenitionPoint<T>(ref T agnetContext, Vector3 destinationPoint) where T: INavAgentContext, IAgentProcessorContext;

        public abstract void Update<T>(ref T navAgentContext) where T: INavAgentContext, IAgentProcessorContext;

    }
}
