using GameServer.Navigation.Core.Tiles.Meta;
using GameServer.Navigation.NavigationMesh;
using System;
using System.Numerics;


namespace GameServer.Navigation.Core.Tools.BoundaryExtractor
{

    internal static class NavTileBoundaryEdgeExtractor
    {
        private const float BoundaryEpsilon = 0.001f;

        public static int Extract(NavMesh navMesh, NavigationTileBounds bounds, Span<NavTileBoundaryEdge> result)
        {
            float minX = -bounds.Pivot.X * bounds.Size;
            float maxX = minX + bounds.Size;

            float minZ = -bounds.Pivot.Y * bounds.Size;
            float maxZ = minZ + bounds.Size;

            int count = 0;

            for (int triangleIndex = 0; triangleIndex < navMesh.TriangleCount; triangleIndex++)
            {
                for (byte edgeIndex = 0; edgeIndex < 3; edgeIndex++)
                {
                    if (navMesh.GetNeighborCount(triangleIndex, edgeIndex) > 0)
                        continue;

                    navMesh.GetTriangleEdge(triangleIndex, edgeIndex, out Vector3 start, out Vector3 end);

                    if (!TryGetBoundaryDirection(start, end, minX, maxX, minZ, maxZ, out NavTileDirection direction))
                        continue;

                    result[count++] = new NavTileBoundaryEdge(triangleIndex, edgeIndex, direction, start, end);
                }
            }

            return count;
        }

        private static bool TryGetBoundaryDirection(Vector3 start, Vector3 end, float minX, float maxX, float minZ, float maxZ, out NavTileDirection direction)
        {
            if (IsOnBoundary(start.X, end.X, minX))
            {
                direction = NavTileDirection.West;
                return true;
            }

            if (IsOnBoundary(start.X, end.X, maxX))
            {
                direction = NavTileDirection.East;
                return true;
            }

            if (IsOnBoundary(start.Z, end.Z, maxZ))
            {
                direction = NavTileDirection.North;
                return true;
            }

            if (IsOnBoundary(start.Z, end.Z, minZ))
            {
                direction = NavTileDirection.South;
                return true;
            }

            direction = default;
            return false;
        }

        private static bool IsOnBoundary(float start, float end, float boundary)
        {
            return MathF.Abs(start - boundary) <= BoundaryEpsilon &&
                   MathF.Abs(end - boundary) <= BoundaryEpsilon;
        }
    }
}
