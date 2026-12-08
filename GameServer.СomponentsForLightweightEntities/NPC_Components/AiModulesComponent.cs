using EntityLib.Infrastructure;
using GameServer.Domain.Services.Ai.Modules;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.СomponentsForLightweightEntities.NPC_Components
{
    public struct AiModulesComponent : IComponent
    {
        public AiStatelesModule[] Modules;
    }
}
