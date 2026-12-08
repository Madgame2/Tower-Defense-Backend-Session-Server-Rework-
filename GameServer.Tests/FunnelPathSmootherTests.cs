using GameServer.Navigation.NavigationMesh;
using GameServer.Navigation.NavigationMesh.Query.Models;
using GameServer.Navigation.NavigationMesh.Query.PathFinder.Model;
using GameServer.Navigation.NavigationMesh.Query.PathSmoother;
using GameServer.Navigation.NavigationMesh.Query.PathSmoother.Models;
using GameServer.Navigation.NavigationMesh.Query.PathSmoother.Modules;
using GameServer.Navigation.NavigationMesh.Query.PathSmoother.Modules.Unfolding;
using GameServer.Navigation.NavigationMesh.Query.PortalBuilder;
using GameServer.Navigation.NavigationMesh.Query.PortalBuilder.Models;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Tests
{
    public sealed class FunnelPathSmootherTests
    {
        [Fact]
        public void Smooth_SingleTriangle_ReturnsStartAndGoal()
        {
            using NavMesh navMesh = NavMeshTestFactory.CreateNavMesh(new[]
            {
            NavMeshTestFactory.Triangle(new Vector3(0f, 0f, 0f), new Vector3(10f, 0f, 0f), new Vector3(0f, 0f, 10f))
        });

            using NavMeshPathCorridor corridor = NavMeshTestFactory.CreateCorridor(new[] { 0 });

            Vector3 start = new(1f, 0f, 1f);
            Vector3 goal = new(5f, 0f, 2f);

            using NavMeshPortalSequence portals = NavMeshPortalBuilder.Build(navMesh, corridor, start, goal);
            using NavMeshPath path = FunnelPathSmoother.Smooth(navMesh, corridor, portals);

            Assert.Equal(2, path.Count);
            Assert.Equal(start, path.Corners[0]);
            Assert.Equal(goal, path.Corners[1]);
        }

        [Fact]
        public void Smooth_NonCoplanarTriangles_ReturnsStartAndGoal()
        {
            Vector3 start = new(0.5f, 0f, 1f);
            Vector3 goal = new(1.4f, 1f, -0.5f);

            Vector3[][] triangles =
            {
            NavMeshTestFactory.Triangle(new Vector3(0f, 0f, 0f), new Vector3(2f, 0f, 0f), new Vector3(0f, 0f, 2f)),
            NavMeshTestFactory.Triangle(new Vector3(2f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(2f, 2f, -1f))
        };

            using NavMesh navMesh = NavMeshTestFactory.CreateNavMesh(triangles, NavMeshTestFactory.Link(0, 0, 1, 0));
            using NavMeshPathCorridor corridor = NavMeshTestFactory.CreateCorridor(new[] { 0, 1 }, NavMeshTestFactory.Transition(0, 0, 1, 0));
            using NavMeshPortalSequence portals = NavMeshPortalBuilder.Build(navMesh, corridor, start, goal);
            using NavMeshPath path = FunnelPathSmoother.Smooth(navMesh, corridor, portals);

            Assert.Equal(2, path.Count);
            Assert.Equal(start, path.Corners[0]);
            Assert.Equal(goal, path.Corners[1]);
        }

        [Fact]
        public void Unfold_NonCoplanarTriangles_PreservesAllEdgeLengths()
        {
            Vector3 start = new(0.5f, 0f, 1f);
            Vector3 goal = new(1.4f, 1f, -0.5f);

            Vector3[][] triangles =
            {
            NavMeshTestFactory.Triangle(new Vector3(0f, 0f, 0f), new Vector3(2f, 0f, 0f), new Vector3(0f, 0f, 2f)),
            NavMeshTestFactory.Triangle(new Vector3(2f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(2f, 2f, -1f))
        };

            using NavMesh navMesh = NavMeshTestFactory.CreateNavMesh(triangles, NavMeshTestFactory.Link(0, 0, 1, 0));
            using NavMeshPathCorridor corridor = NavMeshTestFactory.CreateCorridor(new[] { 0, 1 }, NavMeshTestFactory.Transition(0, 0, 1, 0));
            using NavMeshPortalSequence portals = NavMeshPortalBuilder.Build(navMesh, corridor, start, goal);

            FunnelInputValidator.Validate(navMesh, corridor, portals,start);

            using UnfoldedNavMeshCorridor unfolded = NavMeshCorridorUnfolder.Unfold(navMesh, corridor, portals);

            Assert.Equal(2, unfolded.TriangleCount);
            Assert.Equal(3, unfolded.PortalCount);

            AssertTriangleEdgeLengths(navMesh, 0, unfolded.Triangles[0]);
            AssertTriangleEdgeLengths(navMesh, 1, unfolded.Triangles[1]);

            UnfoldedNavMeshPortal portal = unfolded.Portals[1];

            navMesh.GetTriangleEdge(0, 0, out Vector3 edgeStart3D, out Vector3 edgeEnd3D);

            float originalLength = Vector3.Distance(edgeStart3D, edgeEnd3D);
            float unfoldedLength = Vector2.Distance(portal.EdgeStart2D, portal.EdgeEnd2D);

            Assert.InRange(MathF.Abs(originalLength - unfoldedLength), 0f, 0.0001f);
        }

        [Fact]
        public void Smooth_NonAdjacentTriangles_Throws()
        {
            Vector3[][] triangles =
            {
            NavMeshTestFactory.Triangle(new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f), new Vector3(0f, 0f, 1f)),
            NavMeshTestFactory.Triangle(new Vector3(10f, 0f, 0f), new Vector3(11f, 0f, 0f), new Vector3(10f, 0f, 1f))
        };

            using NavMesh navMesh = NavMeshTestFactory.CreateNavMesh(triangles, NavMeshTestFactory.Link(0, 0, 1, 0));
            using NavMeshPathCorridor corridor = NavMeshTestFactory.CreateCorridor(new[] { 0, 1 }, NavMeshTestFactory.Transition(0, 0, 1, 0));

            Vector3 start = new(0.2f, 0f, 0.2f);
            Vector3 goal = new(10.2f, 0f, 0.2f);

            using NavMeshPortalSequence portals = NavMeshPortalBuilder.Build(navMesh, corridor, start, goal);

            Assert.Throws<InvalidOperationException>(() => FunnelPathSmoother.Smooth(navMesh, corridor, portals));
        }

        [Fact]
        public void Smooth_StartOutsideFirstTriangle_Throws()
        {
            using NavMesh navMesh = NavMeshTestFactory.CreateNavMesh(new[]
            {
            NavMeshTestFactory.Triangle(new Vector3(0f, 0f, 0f), new Vector3(10f, 0f, 0f), new Vector3(0f, 0f, 10f))
        });

            using NavMeshPathCorridor corridor = NavMeshTestFactory.CreateCorridor(new[] { 0 });

            Vector3 start = new(9f, 0f, 9f);
            Vector3 goal = new(1f, 0f, 1f);

            using NavMeshPortalSequence portals = NavMeshPortalBuilder.Build(navMesh, corridor, start, goal);

            Assert.Throws<InvalidOperationException>(() => FunnelPathSmoother.Smooth(navMesh, corridor, portals));
        }

        [Fact]
        public void Smooth_NullNavMesh_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => FunnelPathSmoother.Smooth(null!, null!, null!));
        }

        [Fact]
        public void Smooth_NullCorridor_Throws()
        {
            using NavMesh navMesh = NavMeshTestFactory.CreateNavMesh(new[]
            {
            NavMeshTestFactory.Triangle(new Vector3(0f, 0f, 0f), new Vector3(10f, 0f, 0f), new Vector3(0f, 0f, 10f))
        });

            Assert.Throws<ArgumentNullException>(() => FunnelPathSmoother.Smooth(navMesh, null!, null!));
        }

        [Fact]
        public void Smooth_NullPortals_Throws()
        {
            using NavMesh navMesh = NavMeshTestFactory.CreateNavMesh(new[]
            {
            NavMeshTestFactory.Triangle(new Vector3(0f, 0f, 0f), new Vector3(10f, 0f, 0f), new Vector3(0f, 0f, 10f))
        });

            using NavMeshPathCorridor corridor = NavMeshTestFactory.CreateCorridor(new[] { 0 });

            Assert.Throws<ArgumentNullException>(() => FunnelPathSmoother.Smooth(navMesh, corridor, null!));
        }

        private static void AssertTriangleEdgeLengths(NavMesh navMesh, int triangleIndex, UnfoldedNavMeshTriangle unfolded)
        {
            for (byte edgeIndex = 0; edgeIndex < 3; edgeIndex++)
            {
                navMesh.GetTriangleEdge(triangleIndex, edgeIndex, out Vector3 start3D, out Vector3 end3D);
                unfolded.GetEdge(edgeIndex, out Vector2 start2D, out Vector2 end2D, out _);

                float originalLength = Vector3.Distance(start3D, end3D);
                float unfoldedLength = Vector2.Distance(start2D, end2D);

                Assert.InRange(MathF.Abs(originalLength - unfoldedLength), 0f, 0.0001f);
            }
        }
    }
}
