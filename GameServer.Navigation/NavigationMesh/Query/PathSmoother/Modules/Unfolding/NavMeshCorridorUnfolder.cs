using GameServer.Navigation.NavigationMesh.Query.PathFinder.Model;
using GameServer.Navigation.NavigationMesh.Query.PathSmoother.Geometry;
using GameServer.Navigation.NavigationMesh.Query.PathSmoother.Models;
using GameServer.Navigation.NavigationMesh.Query.PortalBuilder.Models;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using static GameServer.Navigation.NavigationMesh.Query.PathFinder.Model.NavMeshPathCorridor;

namespace GameServer.Navigation.NavigationMesh.Query.PathSmoother.Modules.Unfolding
{
    internal static class NavMeshCorridorUnfolder
    {
        public static UnfoldedNavMeshCorridor Unfold(NavMesh navMesh, NavMeshPathCorridor corridor, NavMeshPortalSequence portalSequence)
        {
            ReadOnlySpan<int> triangleIndices = corridor.Triangles;
            ReadOnlySpan<NavMeshTransition> transitions = corridor.Transitions;
            ReadOnlySpan<NavMeshPortal> portals = portalSequence.Portals;

            int triangleCount = triangleIndices.Length;
            int portalCount = portals.Length;

            UnfoldedNavMeshTriangle[]? unfoldedTriangles = null;
            UnfoldedNavMeshPortal[]? unfoldedPortals = null;

            try
            {
                unfoldedTriangles = ArrayPool<UnfoldedNavMeshTriangle>.Shared.Rent(triangleCount);
                unfoldedPortals = ArrayPool<UnfoldedNavMeshPortal>.Shared.Rent(portalCount);

                // Первый треугольник.
                NavMeshTriangle3 first3D = NavMeshGeometry.ReadTriangle(navMesh, triangleIndices[0]);
                UnfoldedNavMeshTriangle first2D = NavMeshTriangleUnfolder.UnfoldFirst(first3D);

                unfoldedTriangles[0] = first2D;

                // Начальная позиция.
                Vector3 start3D = portals[0].EdgeStart;
                Vector2 start2D = NavMeshGeometry.MapPointToUnfoldedTriangle(start3D, first3D, first2D);

                unfoldedPortals[0] = new UnfoldedNavMeshPortal(start2D, start2D, start3D, start3D);

                NavMeshTriangle3 current3D = first3D;
                UnfoldedNavMeshTriangle current2D = first2D;

                // Последовательно разворачиваем соседние треугольники.
                for (int i = 0; i < transitions.Length; i++)
                {
                    NavMeshTransition transition = transitions[i];

                    NavMeshTriangle3 next3D = NavMeshGeometry.ReadTriangle(navMesh, triangleIndices[i + 1]);

                    UnfoldedNavMeshTriangle next2D = NavMeshTriangleUnfolder.UnfoldAdjacent(current3D, current2D, transition.EdgeA, next3D, transition.EdgeB, out Vector2 portalStart2D, out Vector2 portalEnd2D);

                    unfoldedTriangles[i + 1] = next2D;

                    NavMeshPortal sourcePortal = portals[i + 1];

                    unfoldedPortals[i + 1] = new UnfoldedNavMeshPortal(portalStart2D, portalEnd2D, sourcePortal.EdgeStart, sourcePortal.EdgeEnd);

                    current3D = next3D;
                    current2D = next2D;
                }

                // Конечная позиция.
                Vector3 goal3D = portals[^1].EdgeStart;
                Vector2 goal2D = NavMeshGeometry.MapPointToUnfoldedTriangle(goal3D, current3D, current2D);

                unfoldedPortals[portalCount - 1] = new UnfoldedNavMeshPortal(goal2D, goal2D, goal3D, goal3D);

                UnfoldedNavMeshCorridor result = new UnfoldedNavMeshCorridor(unfoldedTriangles, triangleCount, unfoldedPortals, portalCount, start2D, goal2D, start3D, goal3D);
                unfoldedTriangles = null;
                unfoldedPortals = null;

                return result;
            }
            finally
            {
                if (unfoldedTriangles is not null)
                    ArrayPool<UnfoldedNavMeshTriangle>.Shared.Return(unfoldedTriangles);

                if (unfoldedPortals is not null)
                    ArrayPool<UnfoldedNavMeshPortal>.Shared.Return(unfoldedPortals);
            }
        }
    }
}
