using GameServer.Application.Components.GameObjectsComponents;
using GameServer.Application.Components.GameObjectsComponents.HitBoxes.Meta;
using GameServer.Application.Services.HitBoxesColitionService.ChcekModulesRegister.Interfaces;
using GameServer.Domain.Services.HitBoxColission.Interffaces;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Application.Services.HitBoxCollision
{
    public class HitBoxCollisionService : IHitBoxCollisionService
    {
        private readonly ICollisionCheckStateryRegister _collisionCheckStateryRegister;

        public HitBoxCollisionService(ICollisionCheckStateryRegister collisionCheckStateryRegister)
        {
            _collisionCheckStateryRegister = collisionCheckStateryRegister;
        }

        public bool TryComputeContactPoint(
            in HitboxData firstObject,
            in Matrix4x4 firstObjectTransform,
            in HitboxData secondObject,
            in Matrix4x4 secondObjectTransform,
            out Vector3 contactPoint,
            out Vector3 normal)
        {
            if (!_collisionCheckStateryRegister.TryGetCheckModule(
                    firstObject.ShapeType,
                    secondObject.ShapeType,
                    out var checkModule))
            {
                contactPoint = default;
                normal = default;

                throw new NotSupportedException(
                    $"No collision check module registered for " +
                    $"{firstObject.ShapeType} and {secondObject.ShapeType}.");
            }

            return checkModule.TryComputeContactPoint(
                in firstObject,
                in firstObjectTransform,
                in secondObject,
                in secondObjectTransform,
                out contactPoint,
                out normal);
        }

        public bool TryComputePenetration(
            in HitboxData firstObject,
            in Matrix4x4 firstObjectTransform,
            in HitboxData secondObject,
            in Matrix4x4 secondObjectTransform,
            out Vector3 direction,
            out float depth)
        {

            if (!_collisionCheckStateryRegister.TryGetCheckModule(firstObject.ShapeType, secondObject.ShapeType, out var checkModule))
            {
                direction = default;
                depth = 0f;

                throw new NotSupportedException(
                    $"No collision check module registered for " +
                    $"{firstObject.ShapeType} and {secondObject.ShapeType}.");

            }

            return checkModule.TryComputePenetration(
                    in firstObject,
                    in firstObjectTransform,
                    in secondObject,
                    in secondObjectTransform,
                    out direction,
                    out depth);
        }
    }
}
