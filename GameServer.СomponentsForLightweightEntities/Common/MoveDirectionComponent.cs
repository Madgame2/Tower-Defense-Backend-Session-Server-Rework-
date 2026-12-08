using EntityLib.Infrastructure;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.СomponentsForLightweightEntities.Common
{
    public struct MoveDirectionComponent : IComponent
    {
        public Vector3 Direction;
    }
}
