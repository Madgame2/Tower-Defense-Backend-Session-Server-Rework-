using EntityLib.Infrastructure;
using GameServer.Domain.NPC.Meta;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.СomponentsForLightweightEntities.NPC_Components
{
    public struct RelationshipTypeComponent : IComponent
    {
        public NpcType BehaviorType;
    }
}
