using GameServer.Application.Components.GameObjectsComponents.HitBoxes.Meta;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Domain.Services.HitBoxColission.Interffaces
{
    public interface IHitBoxCollisionService
    {
        bool TryComputePenetration(
            in HitboxData firestObject,
            in Matrix4x4 firstObjectTransform,
            in HitboxData secondObject,
            in Matrix4x4 secondObjectTransform,
            out Vector3 direction,
            out float depth);

        bool TryComputeContactPoint(
            in HitboxData firestObject,
            in Matrix4x4 firstObjectTransform,
            in HitboxData secondObject,
            in Matrix4x4 secondObjectTransform,
            out Vector3 contactPoint,
            out Vector3 normal);
    }
}
