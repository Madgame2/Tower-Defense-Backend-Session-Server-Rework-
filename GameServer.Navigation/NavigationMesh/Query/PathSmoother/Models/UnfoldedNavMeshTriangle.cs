using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.NavigationMesh.Query.PathSmoother.Models
{

    internal readonly struct UnfoldedNavMeshTriangle
    {
        public readonly Vector2 A;
        public readonly Vector2 B;
        public readonly Vector2 C;

        public UnfoldedNavMeshTriangle(
            Vector2 a,
            Vector2 b,
            Vector2 c)
        {
            A = a;
            B = b;
            C = c;
        }

        public void GetEdge(
            int edgeIndex,
            out Vector2 edgeStart,
            out Vector2 edgeEnd,
            out Vector2 opposite)
        {
            switch (edgeIndex)
            {
                case 0:
                    edgeStart = A;
                    edgeEnd = B;
                    opposite = C;
                    break;

                case 1:
                    edgeStart = B;
                    edgeEnd = C;
                    opposite = A;
                    break;

                case 2:
                    edgeStart = C;
                    edgeEnd = A;
                    opposite = B;
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(edgeIndex));
            }
        }

        public static UnfoldedNavMeshTriangle CreateFromEdge(
            int edgeIndex,
            Vector2 edgeStart,
            Vector2 edgeEnd,
            Vector2 opposite)
        {
            return edgeIndex switch
            {
                0 => new UnfoldedNavMeshTriangle(
                    edgeStart,
                    edgeEnd,
                    opposite),

                1 => new UnfoldedNavMeshTriangle(
                    opposite,
                    edgeStart,
                    edgeEnd),

                2 => new UnfoldedNavMeshTriangle(
                    edgeEnd,
                    opposite,
                    edgeStart),

                _ => throw new ArgumentOutOfRangeException(nameof(edgeIndex))
            };
        }
    }
}
