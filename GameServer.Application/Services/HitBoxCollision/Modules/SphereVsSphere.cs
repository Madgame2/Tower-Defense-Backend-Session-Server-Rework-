using GameServer.Application.Components.GameObjectsComponents;
using GameServer.Application.Components.GameObjectsComponents.HitBoxes.Meta;
using GameServer.Application.Components.GameObjectsComponents.HitBoxes.Meta.Enums;
using GameServer.GameObjectComponentsAndServices.Services.HitBoxesColitionService.CheckModules.Base;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.GameObjectComponentsAndServices.Services.HitBoxesColitionService.CheckModules
{
    internal class SphereVsSphere : ShapesCompareModule
    {
        public override HitboxShapeType ShapeType1 => HitboxShapeType.Sphere;

        public override HitboxShapeType ShapeType2 => HitboxShapeType.Sphere;

        public override bool TryComputeContactPoint(
            in HitboxData firstObject,
            in Matrix4x4 firstObjectTransform,
            in HitboxData secondObject,
            in Matrix4x4 secondObjectTransform,
            out Vector3 contactPoint,
            out Vector3 normal)
        {
            var firstSphere = firstObject.Shape.Sphere;
            var secondSphere = secondObject.Shape.Sphere;

            var firstCenter = Vector3.Transform(
                firstSphere.Center,
                firstObjectTransform);

            var secondCenter = Vector3.Transform(
                secondSphere.Center,
                secondObjectTransform);

            var delta = secondCenter - firstCenter;

            var distanceSquared = delta.LengthSquared();
            var radiusSum = firstSphere.Radius + secondSphere.Radius;

            if (distanceSquared > radiusSum * radiusSum)
            {
                contactPoint = default;
                normal = default;
                return false;
            }

            if (distanceSquared > 1e-12f)
            {
                normal = delta / MathF.Sqrt(distanceSquared);
            }
            else
            {
                normal = Vector3.UnitX;
            }

            // Точка контакта на поверхности первой сферы.
            contactPoint = firstCenter + normal * firstSphere.Radius;

            return true;
        }

        public override bool TryComputePenetration(in HitboxData firstObject, in Matrix4x4 firstObjectTransform, in HitboxData secondObject, in Matrix4x4 secondObjectTransform, out Vector3 direction, out float depth)
        {
            var firstSphere = firstObject.Shape.Sphere;
            var secondSphere = secondObject.Shape.Sphere;

            Vector3 firstCenter = Vector3.Transform(
                firstSphere.Center, firstObjectTransform);

            Vector3 secondCenter = Vector3.Transform(
                secondSphere.Center, secondObjectTransform);

            Vector3 delta = secondCenter - firstCenter;

            float distanceSquared = delta.LengthSquared();
            float radiusSum = firstSphere.Radius + secondSphere.Radius;

            if (distanceSquared >= radiusSum * radiusSum)
            {
                direction = default;
                depth = 0f;
                return false;
            }

            if (distanceSquared > 0f)
            {
                float distance = MathF.Sqrt(distanceSquared);
                direction = delta / distance;
                depth = radiusSum - distance;
            }
            else
            {
                direction = Vector3.UnitX;
                depth = radiusSum;
            }

            return true;
        }
    }
}
