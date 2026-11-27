using EntityLib.Infrastructure;
using GameServer.Domain.SessionWorld.Interfaces.ReplicationService.Models.Meta;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.СomponentsForLightweightEntities.Common
{
    public struct ObjectTypeComponent : IComponent
    {
        public ObjectType ObjectType;
    }
}
