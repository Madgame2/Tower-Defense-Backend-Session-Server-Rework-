using GameServer.Application.Session.Navigation.Agents.Context;
using GameServer.Domain.Services.Navigation.Agent.Base;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Application.Session.Navigation.Agents
{
    internal class StatefulNavAgent : StatefulNavAgentBase<NavAgentContext>
    {
        public override void Update(ref NavAgentContext context)
        {
            throw new NotImplementedException();
        }
    }
}
