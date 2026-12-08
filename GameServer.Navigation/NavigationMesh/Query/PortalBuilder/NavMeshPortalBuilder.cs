using GameServer.Navigation.NavigationMesh.Query.PathFinder.Model;
using GameServer.Navigation.NavigationMesh.Query.PortalBuilder.Models;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using static GameServer.Navigation.NavigationMesh.Query.PathFinder.Model.NavMeshPathCorridor;

namespace GameServer.Navigation.NavigationMesh.Query.PortalBuilder
{
    internal static class NavMeshPortalBuilder
    {
        public static NavMeshPortalSequence Build(NavMesh navMesh, NavMeshPathCorridor corridor, Vector3 start, Vector3 goal)
        {
            ArgumentNullException.ThrowIfNull(navMesh);
            ArgumentNullException.ThrowIfNull(corridor);

            int portalCount = checked(
                corridor.TransitionCount + 2);

            NavMeshPortal[] portals =
                ArrayPool<NavMeshPortal>.Shared.Rent(portalCount);

            try
            {
                ReadOnlySpan<int> triangles = corridor.Triangles;
                ReadOnlySpan<NavMeshTransition> transitions = corridor.Transitions;

                if (triangles.Length != transitions.Length + 1)
                {
                    throw new InvalidOperationException(
                        "Invalid corridor.");
                }

                portals[0] = new NavMeshPortal(start, start);

                for (int i = 0; i < transitions.Length; i++)
                {
                    NavMeshTransition transition = transitions[i];

                    if (transition.TriangleA != triangles[i] || transition.TriangleB != triangles[i + 1])
                    {
                        throw new InvalidOperationException(
                            $"Invalid transition at index {i}.");
                    }

                    navMesh.GetTriangleEdge(transition.TriangleA, transition.EdgeA, out Vector3 edgeStart, out Vector3 edgeEnd);
                    navMesh.GetTriangleEdge(transition.TriangleB, transition.EdgeB, out Vector3 edgeBStart, out Vector3 edgeBEnd);

                    float directError = Vector3.Distance(edgeStart, edgeBStart) + Vector3.Distance(edgeEnd, edgeBEnd);
                    float reverseError = Vector3.Distance(edgeStart, edgeBEnd) + Vector3.Distance(edgeEnd, edgeBStart);

                    portals[i + 1] = new NavMeshPortal(edgeStart, edgeEnd);
                }

                portals[portalCount - 1] = new NavMeshPortal(goal, goal);

                NavMeshPortalSequence result = new(portals, portalCount);

                portals = null;

                return result;
            }
            finally
            {
                if (portals != null)
                {
                    ArrayPool<NavMeshPortal>.Shared.Return(portals);
                }
            }
        }
    }
}
