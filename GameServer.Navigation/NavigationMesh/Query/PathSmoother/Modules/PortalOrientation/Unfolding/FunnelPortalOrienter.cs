using GameServer.Navigation.NavigationMesh.Query.PathSmoother.Geometry;
using GameServer.Navigation.NavigationMesh.Query.PathSmoother.Models;
using GameServer.Navigation.NavigationMesh.Query.PathSmoother.Modules.PortalOrientation.Models;
using GameServer.Navigation.NavigationMesh.Query.PortalBuilder.Models;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using static GameServer.Navigation.NavigationMesh.Query.PathFinder.Model.NavMeshPathCorridor;

namespace GameServer.Navigation.NavigationMesh.Query.PathSmoother.Modules.PortalOrientation.Unfolding
{
    internal static class FunnelPortalOrienter
    {
        private const float OrientationEpsilon = 0.000001f;

        public static void Build(ReadOnlySpan<NavMeshTransition> transitions, UnfoldedNavMeshCorridor unfolded, ReadOnlySpan<NavMeshPortal> sourcePortals, Span<OrientedNavMeshPortal> destination)
        {
            ReadOnlySpan<UnfoldedNavMeshTriangle> triangles = unfolded.Triangles;
            ReadOnlySpan<UnfoldedNavMeshPortal> portals = unfolded.Portals;

            // Начальный портал.
            UnfoldedNavMeshPortal start = portals[0];
            Vector3 start3D = sourcePortals[0].EdgeStart;

            destination[0] = new OrientedNavMeshPortal(start.EdgeStart2D, start.EdgeStart2D, start3D, start3D);

            for (int i = 0; i < transitions.Length; i++)
            {
                NavMeshTransition transition = transitions[i];
                UnfoldedNavMeshTriangle triangle = triangles[i];
                UnfoldedNavMeshPortal portal = portals[i + 1];
                NavMeshPortal sourcePortal = sourcePortals[i + 1];

                triangle.GetEdge(transition.EdgeA, out Vector2 edgeStart, out Vector2 edgeEnd, out Vector2 opposite);

                float side = NavMeshGeometry.Cross(edgeEnd - edgeStart, opposite - edgeStart);
                float scale = (edgeEnd - edgeStart).Length() * (opposite - edgeStart).Length();

                if (MathF.Abs(side) <= OrientationEpsilon * MathF.Max(1f, scale))
                    throw new InvalidOperationException($"Cannot determine orientation of portal {i + 1}: source triangle is degenerate.");

                if (side > 0f)
                {
                    destination[i + 1] = new OrientedNavMeshPortal(portal.EdgeEnd2D, portal.EdgeStart2D, sourcePortal.EdgeEnd, sourcePortal.EdgeStart);
                }
                else
                {
                    destination[i + 1] = new OrientedNavMeshPortal(portal.EdgeStart2D, portal.EdgeEnd2D, sourcePortal.EdgeStart, sourcePortal.EdgeEnd);
                }
            }

            // Конечный портал.
            UnfoldedNavMeshPortal goal = portals[^1];
            Vector3 goal3D = sourcePortals[^1].EdgeStart;

            destination[^1] = new OrientedNavMeshPortal(goal.EdgeStart2D, goal.EdgeStart2D, goal3D, goal3D);
        }
    }
}
