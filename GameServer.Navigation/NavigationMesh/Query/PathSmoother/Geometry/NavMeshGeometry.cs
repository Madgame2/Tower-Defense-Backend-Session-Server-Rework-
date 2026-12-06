using GameServer.Navigation.NavigationMesh.Query.PathSmoother.Models;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.NavigationMesh.Query.PathSmoother.Geometry
{
    internal static class NavMeshGeometry
    {
        public const float AbsolutePositionEpsilon = 0.00001f;
        public const float RelativePositionEpsilon = 0.00001f;
        public const float CoordinatePrecisionEpsilon = 0.0000001f;
        public const float BarycentricEpsilon = 0.0001f;
        public const float AreaEpsilon = 0.000001f;

        public static NavMeshTriangle3 ReadTriangle(NavMesh navMesh, int triangleIndex)
        {
            navMesh.GetTriangleEdge(triangleIndex, 0, out Vector3 a, out Vector3 b);
            navMesh.GetTriangleEdge(triangleIndex, 1, out _, out Vector3 c);

            return new NavMeshTriangle3(a, b, c);
        }

        public static bool IsFinite(Vector3 value)
        {
            return float.IsFinite(value.X) && float.IsFinite(value.Y) && float.IsFinite(value.Z);
        }

        public static bool IsNonDegenerate(NavMeshTriangle3 triangle)
        {
            if (!IsFinite(triangle.A) || !IsFinite(triangle.B) || !IsFinite(triangle.C))
                return false;

            float scale = triangle.GetScale();

            if (scale <= AbsolutePositionEpsilon)
                return false;

            float area = Vector3.Cross(triangle.B - triangle.A, triangle.C - triangle.A).Length();

            return area > scale * scale * AreaEpsilon;
        }

        public static float GetPositionTolerance(Vector3 a, Vector3 b, float geometryScale)
        {
            float coordinateScale = MathF.Max(MaxAbsComponent(a), MaxAbsComponent(b));

            return MathF.Max(AbsolutePositionEpsilon, MathF.Max(geometryScale * RelativePositionEpsilon, coordinateScale * CoordinatePrecisionEpsilon));
        }

        public static bool SamePosition(Vector3 a, Vector3 b, float geometryScale)
        {
            float tolerance = GetPositionTolerance(a, b, geometryScale);

            return Vector3.DistanceSquared(a, b) <= tolerance * tolerance;
        }

        public static float Cross(Vector2 a, Vector2 b)
        {
            return a.X * b.Y - a.Y * b.X;
        }

        public static Vector3 GetBarycentricCoordinates(Vector3 point, NavMeshTriangle3 triangle)
        {
            Vector3 ab = triangle.B - triangle.A;
            Vector3 ac = triangle.C - triangle.A;
            Vector3 ap = point - triangle.A;

            float d00 = Vector3.Dot(ab, ab);
            float d01 = Vector3.Dot(ab, ac);
            float d11 = Vector3.Dot(ac, ac);
            float d20 = Vector3.Dot(ap, ab);
            float d21 = Vector3.Dot(ap, ac);

            float denominator = d00 * d11 - d01 * d01;

            float v = (d11 * d20 - d01 * d21) / denominator;
            float w = (d00 * d21 - d01 * d20) / denominator;
            float u = 1f - v - w;

            return new Vector3(u, v, w);
        }

        public static bool IsPointOnTriangle(Vector3 point, NavMeshTriangle3 triangle)
        {
            if (!IsFinite(point))
                return false;

            Vector3 barycentric = GetBarycentricCoordinates(point, triangle);

            if (barycentric.X < -BarycentricEpsilon || barycentric.Y < -BarycentricEpsilon || barycentric.Z < -BarycentricEpsilon)
                return false;

            Vector3 projected = triangle.A * barycentric.X + triangle.B * barycentric.Y + triangle.C * barycentric.Z;

            float tolerance = GetPositionTolerance(point, projected, triangle.GetScale());

            return Vector3.DistanceSquared(point, projected) <= tolerance * tolerance;
        }

        public static Vector2 MapPointToUnfoldedTriangle(Vector3 point, NavMeshTriangle3 triangle3D, UnfoldedNavMeshTriangle triangle2D)
        {
            Vector3 barycentric = GetBarycentricCoordinates(point, triangle3D);

            return triangle2D.A * barycentric.X + triangle2D.B * barycentric.Y + triangle2D.C * barycentric.Z;
        }

        private static float MaxAbsComponent(Vector3 value)
        {
            return MathF.Max(MathF.Abs(value.X), MathF.Max(MathF.Abs(value.Y), MathF.Abs(value.Z)));
        }
    }
}
