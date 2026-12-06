using GameServer.Navigation.NavigationMesh.Query.PathSmoother.Geometry;
using GameServer.Navigation.NavigationMesh.Query.PathSmoother.Models;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.NavigationMesh.Query.PathSmoother.Modules.Unfolding
{
    internal static class NavMeshTriangleUnfolder
    {
        public static UnfoldedNavMeshTriangle UnfoldFirst(NavMeshTriangle3 triangle)
        {
            float ab = Vector3.Distance(triangle.A, triangle.B);
            float ac = Vector3.Distance(triangle.A, triangle.C);
            float bc = Vector3.Distance(triangle.B, triangle.C);

            float x = (ac * ac + ab * ab - bc * bc) / (2f * ab);
            float heightSquared = ac * ac - x * x;

            float tolerance = MathF.Max(ab * ab, ac * ac) * NavMeshGeometry.AreaEpsilon;

            if (heightSquared < -tolerance)
                throw new InvalidOperationException("Cannot unfold the first triangle.");

            float y = MathF.Sqrt(MathF.Max(0f, heightSquared));

            return new UnfoldedNavMeshTriangle(new Vector2(0f, 0f), new Vector2(ab, 0f), new Vector2(x, y));
        }

        public static UnfoldedNavMeshTriangle UnfoldAdjacent(NavMeshTriangle3 source3D, UnfoldedNavMeshTriangle source2D, byte sourceEdgeIndex, NavMeshTriangle3 destination3D, byte destinationEdgeIndex, out Vector2 portalStart2D, out Vector2 portalEnd2D)
        {
            source3D.GetEdge(sourceEdgeIndex, out Vector3 sourceStart3D, out Vector3 sourceEnd3D, out _);
            source2D.GetEdge(sourceEdgeIndex, out Vector2 sourceStart2D, out Vector2 sourceEnd2D, out Vector2 sourceOpposite2D);

            destination3D.GetEdge(destinationEdgeIndex, out Vector3 destinationStart3D, out Vector3 destinationEnd3D, out Vector3 destinationOpposite3D);

            float scale = MathF.Max(source3D.GetScale(), destination3D.GetScale());

            bool sameDirection = NavMeshGeometry.SamePosition(destinationStart3D, sourceStart3D, scale);

            // Переносим концы destination edge в развёрнутую систему координат.
            Vector2 destinationStart2D = sameDirection ? sourceStart2D : sourceEnd2D;
            Vector2 destinationEnd2D = sameDirection ? sourceEnd2D : sourceStart2D;

            portalStart2D = sourceStart2D;
            portalEnd2D = sourceEnd2D;

            Vector2 destinationOpposite2D = UnfoldOppositeVertex(sourceStart2D, sourceEnd2D, sourceOpposite2D, sourceStart3D, destinationOpposite3D, sourceEnd3D);

            return UnfoldedNavMeshTriangle.CreateFromEdge(destinationEdgeIndex, destinationStart2D, destinationEnd2D, destinationOpposite2D);
        }

        private static Vector2 UnfoldOppositeVertex(Vector2 edgeStart2D, Vector2 edgeEnd2D, Vector2 sourceOpposite2D, Vector3 edgeStart3D, Vector3 destinationOpposite3D, Vector3 edgeEnd3D)
        {
            Vector2 edge = edgeEnd2D - edgeStart2D;
            float edgeLength = edge.Length();

            float distanceStart = Vector3.Distance(destinationOpposite3D, edgeStart3D);
            float distanceEnd = Vector3.Distance(destinationOpposite3D, edgeEnd3D);

            float x = (distanceStart * distanceStart + edgeLength * edgeLength - distanceEnd * distanceEnd) / (2f * edgeLength);
            float heightSquared = distanceStart * distanceStart - x * x;

            float tolerance = MathF.Max(distanceStart * distanceStart, edgeLength * edgeLength) * NavMeshGeometry.AreaEpsilon;

            if (heightSquared < -tolerance)
                throw new InvalidOperationException("Cannot unfold adjacent triangle.");

            float height = MathF.Sqrt(MathF.Max(0f, heightSquared));

            Vector2 direction = edge / edgeLength;
            Vector2 perpendicular = new Vector2(-direction.Y, direction.X);

            float sourceSide = NavMeshGeometry.Cross(edge, sourceOpposite2D - edgeStart2D);
            float oppositeSide = sourceSide > 0f ? -1f : 1f;

            return edgeStart2D + direction * x + perpendicular * (height * oppositeSide);
        }
    }
}
