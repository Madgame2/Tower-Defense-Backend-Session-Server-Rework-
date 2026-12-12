using EntityLib.Infrastructure;
using GameServer.Application.Session.Navigation.Agents.Context.Base;
using GameServer.Domain.Services.Navigation.Agent;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.СomponentsForLightweightEntities.NPC_Components
{
    public struct NavAgentComponent<T>: IComponent where T: INavAgentContext
    {
        public INavigationAgent<T> StatelesNavAgent;
        public T Context;
    }
}
