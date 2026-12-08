using EntityLib.Infrastructure;
using GameServer.Domain.Services.Ai;
using GameServer.Domain.Services.Ai.Base;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.СomponentsForLightweightEntities.NPC_Components
{
    public struct NpcAiControllerComponent : IComponent
    {
        public StatelessAIController AiController;
    }
}
