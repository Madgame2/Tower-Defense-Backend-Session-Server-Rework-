using GameServer.Application.Components.GameObjectsComponents;
using GameServer.Application.Components.GameObjectsComponents.HitBoxes.Meta;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.GameObjectComponentsAndServices.Services.HitBoxesColitionService.CheckModules.Base
{
    public abstract class CollisionCheckModule
    {
        public abstract bool TryComputePenetration(in HitboxData firstObject, in Matrix4x4 firstObjectTransform, in HitboxData secondObject, in Matrix4x4 secondObjectTransform, out Vector3 direction, out float depth);

        public abstract bool TryComputeContactPoint(in HitboxData firstObject, in Matrix4x4 firstObjectTransform, in HitboxData secondObject, in Matrix4x4 secondObjectTransform, out Vector3 contactPoint, out Vector3 normal);
    }
}
