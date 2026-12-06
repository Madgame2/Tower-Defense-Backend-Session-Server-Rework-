using GameServer.Navigation.NavigationMesh.Query.PathSmoother.Models;
using GameServer.Navigation.NavigationMesh.Query.PathSmoother.Modules.PortalOrientation.Models;
using GameServer.Navigation.NavigationMesh.Query.PathSmoother.Modules.PortalOrientation.Unfolding;
using GameServer.Navigation.NavigationMesh.Query.PortalBuilder.Models;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using static GameServer.Navigation.NavigationMesh.Query.PathFinder.Model.NavMeshPathCorridor;

namespace GameServer.Tests
{
    public sealed class FunnelPortalOrienterTests
    {
        [Theory]
        [InlineData(1)]
        [InlineData(-1)]
        public void Build_DeterminesPortalSidesFromTriangleWinding(int winding)
        {
            Vector2 edgeStart = Vector2.Zero;
            Vector2 edgeEnd = Vector2.UnitX;
            Vector2 opposite = new(0f, winding);

            UnfoldedNavMeshTriangle first = new(edgeStart, edgeEnd, opposite);
            UnfoldedNavMeshTriangle second = new(new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(1f, -1f));

            Vector3 edgeStart3D = Vector3.Zero;
            Vector3 edgeEnd3D = Vector3.UnitX;

            UnfoldedNavMeshPortal startPortal = new(Vector2.Zero, Vector2.Zero, Vector3.Zero, Vector3.Zero);
            UnfoldedNavMeshPortal transitionPortal = new(edgeStart, edgeEnd, edgeStart3D, edgeEnd3D);
            UnfoldedNavMeshPortal goalPortal = new(Vector2.One, Vector2.One, Vector3.One, Vector3.One);

            using UnfoldedNavMeshCorridor unfolded = CreateUnfoldedCorridor(first, second, startPortal, transitionPortal, goalPortal);

            NavMeshTransition[] transitions = { Transition(0, 0, 1, 0) };

            NavMeshPortal[] sourcePortals =
            {
        new(Vector3.Zero, Vector3.Zero),
        new(edgeStart3D, edgeEnd3D),
        new(Vector3.One, Vector3.One)
    };

            OrientedNavMeshPortal[] result = new OrientedNavMeshPortal[3];

            FunnelPortalOrienter.Build(transitions, unfolded, sourcePortals, result);

            if (winding > 0)
            {
                Assert.Equal(edgeEnd, result[1].Left);
                Assert.Equal(edgeStart, result[1].Right);

                Assert.Equal(edgeEnd3D, result[1].Left3D);
                Assert.Equal(edgeStart3D, result[1].Right3D);
            }
            else
            {
                Assert.Equal(edgeStart, result[1].Left);
                Assert.Equal(edgeEnd, result[1].Right);

                Assert.Equal(edgeStart3D, result[1].Left3D);
                Assert.Equal(edgeEnd3D, result[1].Right3D);
            }
        }

        private static UnfoldedNavMeshCorridor CreateUnfoldedCorridor(UnfoldedNavMeshTriangle first, UnfoldedNavMeshTriangle second, UnfoldedNavMeshPortal start, UnfoldedNavMeshPortal transition, UnfoldedNavMeshPortal goal)
        {
            UnfoldedNavMeshTriangle[] triangles = ArrayPool<UnfoldedNavMeshTriangle>.Shared.Rent(2);
            UnfoldedNavMeshPortal[] portals = ArrayPool<UnfoldedNavMeshPortal>.Shared.Rent(3);

            triangles[0] = first;
            triangles[1] = second;

            portals[0] = start;
            portals[1] = transition;
            portals[2] = goal;

            return new UnfoldedNavMeshCorridor(triangles, 2, portals, 3, start.EdgeStart2D, goal.EdgeStart2D, start.EdgeStart3D, goal.EdgeStart3D);
        }

        private static NavMeshTransition Transition(int triangleA, byte edgeA, int triangleB, byte edgeB)
        {
            return new NavMeshTransition
            {
                TriangleA = triangleA,
                EdgeA = edgeA,
                TriangleB = triangleB,
                EdgeB = edgeB
            };
        }
    }
}
