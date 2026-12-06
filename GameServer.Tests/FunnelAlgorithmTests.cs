using GameServer.Navigation.NavigationMesh.Query.PathSmoother.Modules.Funnel;
using GameServer.Navigation.NavigationMesh.Query.PathSmoother.Modules.Funnel.Models;
using GameServer.Navigation.NavigationMesh.Query.PathSmoother.Modules.PortalOrientation.Models;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Tests
{
    public sealed class FunnelAlgorithmTests
    {
        [Fact]
        public void Build_StraightCorridor_ReturnsOnlyStartAndGoal()
        {
            Vector2 start = new(0f, 1f);
            Vector2 goal = new(2f, 1f);

            OrientedNavMeshPortal[] portals =
            {
            PointPortal(start),
            GatePortal(new Vector2(1f, 2f), new Vector2(1f, 0f)),
            PointPortal(goal)
        };

            FunnelCorner[] corners = new FunnelCorner[portals.Length];

            int count = FunnelAlgorithm.Build(portals, corners);

            Assert.Equal(2, count);
            Assert.Equal(start, corners[0].Position2D);
            Assert.Equal(goal, corners[1].Position2D);
        }

        [Fact]
        public void Build_RequiresLeftTurn_AddsLeftPortalVertex()
        {
            Vector2 start = new(0f, 0f);
            Vector2 left = new(1f, 2f);
            Vector2 right = new(1f, 0f);
            Vector2 goal = new(2f, 5f);

            OrientedNavMeshPortal[] portals =
            {
            PointPortal(start),
            GatePortal(left, right),
            PointPortal(goal)
        };

            FunnelCorner[] corners = new FunnelCorner[portals.Length];

            int count = FunnelAlgorithm.Build(portals, corners);

            Assert.Equal(3, count);
            Assert.Equal(start, corners[0].Position2D);
            Assert.Equal(left, corners[1].Position2D);
            Assert.Equal(goal, corners[2].Position2D);
            Assert.Equal(1, corners[1].PortalIndex);
        }

        [Fact]
        public void Build_RequiresRightTurn_AddsRightPortalVertex()
        {
            Vector2 start = new(0f, 0f);
            Vector2 left = new(1f, 2f);
            Vector2 right = new(1f, 0f);
            Vector2 goal = new(2f, -5f);

            OrientedNavMeshPortal[] portals =
            {
            PointPortal(start),
            GatePortal(left, right),
            PointPortal(goal)
        };

            FunnelCorner[] corners = new FunnelCorner[portals.Length];

            int count = FunnelAlgorithm.Build(portals, corners);

            Assert.Equal(3, count);
            Assert.Equal(start, corners[0].Position2D);
            Assert.Equal(right, corners[1].Position2D);
            Assert.Equal(goal, corners[2].Position2D);
            Assert.Equal(1, corners[1].PortalIndex);
        }

        [Fact]
        public void Build_SinglePointCorridor_DoesNotDuplicateCorner()
        {
            Vector2 position = new(2f, 3f);

            OrientedNavMeshPortal[] portals =
            {
            PointPortal(position),
            PointPortal(position)
        };

            FunnelCorner[] corners = new FunnelCorner[portals.Length];

            int count = FunnelAlgorithm.Build(portals, corners);

            Assert.Equal(1, count);
            Assert.Equal(position, corners[0].Position2D);
        }

        [Fact]
        public void Build_WithoutStartAndGoalPortals_Throws()
        {
            OrientedNavMeshPortal[] portals =
            {
            PointPortal(Vector2.Zero)
        };

            FunnelCorner[] corners = new FunnelCorner[1];

            Assert.Throws<ArgumentException>(() => FunnelAlgorithm.Build(portals, corners));
        }

        [Fact]
        public void Build_WithInsufficientDestinationBuffer_Throws()
        {
            OrientedNavMeshPortal[] portals =
            {
            PointPortal(Vector2.Zero),
            GatePortal(Vector2.One, Vector2.Zero),
            PointPortal(new Vector2(2f, 2f))
        };

            FunnelCorner[] corners = new FunnelCorner[1];

            Assert.Throws<ArgumentException>(() => FunnelAlgorithm.Build(portals, corners));
        }

        private static OrientedNavMeshPortal PointPortal(Vector2 point)
        {
            Vector3 position3D = To3D(point);
            return new OrientedNavMeshPortal(point, point, position3D, position3D);
        }

        private static OrientedNavMeshPortal GatePortal(Vector2 left, Vector2 right)
        {
            return new OrientedNavMeshPortal(left, right, To3D(left), To3D(right));
        }

        private static Vector3 To3D(Vector2 point)
        {
            return new Vector3(point.X, 0f, point.Y);
        }
    }
}
