using EntityLib.Infrastructure;
using System.Numerics;

namespace GameServer.СomponentsForLightweightEntities.Common
{
    public struct RotationComponent : IComponent
    {
        public Quaternion Rotation;
    }
}
