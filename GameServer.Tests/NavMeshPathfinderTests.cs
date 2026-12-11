using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Tracer.Models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Treangulate.Models;
using GameServer.Navigation.NavigationMesh;
using GameServer.Navigation.NavigationMesh.Data;
using GameServer.Navigation.NavigationMesh.Query.PathFinder;
using GameServer.Navigation.NavigationMesh.Query.PathFinder.Model;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using static GameServer.Navigation.NavigationMesh.Query.PathFinder.Model.NavMeshPathCorridor;

namespace GameServer.Tests
{
    public sealed class NavMeshPathfinderTests
    {
        // =====================================================
        // Same triangle
        // =====================================================

        [Fact]
        public void TryFindPath_SameTriangle_ReturnsSingleTriangleCorridor()
        {
            using NavMesh navMesh = CreateNavMesh(
                new[]
                {
                Center(0f, 0f)
                });

            NavMeshPathfinder pathfinder = new(navMesh);

            bool result = pathfinder.TryFindPath(
                0,
                0,
                out NavMeshPathCorridor corridor);

            Assert.True(result);
            Assert.NotNull(corridor);

            using (corridor)
            {
                Assert.Equal(1, corridor.TriangleCount);
                Assert.Equal(0, corridor.TransitionCount);

                Assert.Equal(
                    new[] { 0 },
                    corridor.Triangles.ToArray());

                Assert.Empty(corridor.Transitions.ToArray());
            }
        }


        // =====================================================
        // Direct path
        // =====================================================

        [Fact]
        public void TryFindPath_DirectConnection_ReturnsCorrectCorridor()
        {
            using NavMesh navMesh = CreateNavMesh(
                new[]
                {
                Center(0f, 0f),
                Center(10f, 0f)
                },
                Link(0, 0, 1, 2));

            NavMeshPathfinder pathfinder = new(navMesh);

            bool result = pathfinder.TryFindPath(
                0,
                1,
                out NavMeshPathCorridor corridor);

            Assert.True(result);

            using (corridor)
            {
                Assert.Equal(2, corridor.TriangleCount);
                Assert.Equal(1, corridor.TransitionCount);

                Assert.Equal(
                    new[] { 0, 1 },
                    corridor.Triangles.ToArray());

                AssertTransition(
                    corridor.Transitions[0],
                    0, 0,
                    1, 2);
            }
        }


        // =====================================================
        // Multi-hop path
        // =====================================================

        [Fact]
        public void TryFindPath_MultipleConnections_ReturnsCorrectCorridor()
        {
            using NavMesh navMesh = CreateNavMesh(
                new[]
                {
                Center(0f, 0f),
                Center(10f, 0f),
                Center(20f, 0f)
                },
                Link(0, 0, 1, 2),
                Link(1, 1, 2, 0));

            NavMeshPathfinder pathfinder = new(navMesh);

            bool result = pathfinder.TryFindPath(
                0,
                2,
                out NavMeshPathCorridor corridor);

            Assert.True(result);

            using (corridor)
            {
                Assert.Equal(3, corridor.TriangleCount);
                Assert.Equal(2, corridor.TransitionCount);

                Assert.Equal(
                    new[] { 0, 1, 2 },
                    corridor.Triangles.ToArray());

                AssertTransition(
                    corridor.Transitions[0],
                    0, 0,
                    1, 2);

                AssertTransition(
                    corridor.Transitions[1],
                    1, 1,
                    2, 0);
            }
        }


        // =====================================================
        // Multiple neighbors on one edge
        // =====================================================

        [Fact]
        public void TryFindPath_OneEdgeWithMultipleNeighbors_FindsGoal()
        {
            using NavMesh navMesh = CreateNavMesh(
                new[]
                {
                Center(0f, 0f),
                Center(10f, 0f),
                Center(0f, 10f)
                },

                // Одно ребро Triangle 0 имеет двух соседей.
                Link(0, 0, 1, 0),
                Link(0, 0, 2, 1));

            NavMeshPathfinder pathfinder = new(navMesh);

            Assert.Equal(
                2,
                navMesh.GetNeighborCount(0, 0));

            bool result = pathfinder.TryFindPath(
                0,
                2,
                out NavMeshPathCorridor corridor);

            Assert.True(result);

            using (corridor)
            {
                Assert.Equal(
                    new[] { 0, 2 },
                    corridor.Triangles.ToArray());

                Assert.Equal(1, corridor.TransitionCount);

                AssertTransition(
                    corridor.Transitions[0],
                    0, 0,
                    2, 1);
            }
        }


        // =====================================================
        // A* chooses the cheapest route
        // =====================================================

        [Fact]
        public void TryFindPath_MultipleRoutes_SelectsCheapestRoute()
        {
            using NavMesh navMesh = CreateNavMesh(
                new[]
                {
                Center(0f, 0f),   // T0: Start
                Center(10f, 0f),  // T1: Short route
                Center(0f, 30f),  // T2: Long route
                Center(20f, 0f)   // T3: Goal
                },

                // Short route: T0 -> T1 -> T3.
                Link(0, 0, 1, 0),
                Link(1, 1, 3, 0),

                // Long route: T0 -> T2 -> T3.
                Link(0, 1, 2, 0),
                Link(2, 1, 3, 1));

            NavMeshPathfinder pathfinder = new(navMesh);

            bool result = pathfinder.TryFindPath(
                0,
                3,
                out NavMeshPathCorridor corridor);

            Assert.True(result);

            using (corridor)
            {
                Assert.Equal(
                    new[] { 0, 1, 3 },
                    corridor.Triangles.ToArray());

                Assert.Equal(2, corridor.TransitionCount);

                AssertTransition(
                    corridor.Transitions[0],
                    0, 0,
                    1, 0);

                AssertTransition(
                    corridor.Transitions[1],
                    1, 1,
                    3, 0);
            }
        }


        // =====================================================
        // Unreachable goal
        // =====================================================

        [Fact]
        public void TryFindPath_UnreachableGoal_ReturnsFalse()
        {
            using NavMesh navMesh = CreateNavMesh(
                new[]
                {
                Center(0f, 0f),
                Center(10f, 0f),
                Center(20f, 0f)
                },
                Link(0, 0, 1, 0));

            NavMeshPathfinder pathfinder = new(navMesh);

            bool result = pathfinder.TryFindPath(
                0,
                2,
                out NavMeshPathCorridor corridor);

            Assert.False(result);
            Assert.Null(corridor);
        }


        // =====================================================
        // Invalid indices
        // =====================================================

        [Theory]
        [InlineData(-1, 1)]
        [InlineData(2, 1)]
        [InlineData(0, -1)]
        [InlineData(0, 2)]
        public void TryFindPath_InvalidTriangleIndex_Throws(
            int startTriangle,
            int goalTriangle)
        {
            using NavMesh navMesh = CreateNavMesh(
                new[]
                {
                Center(0f, 0f),
                Center(10f, 0f)
                },
                Link(0, 0, 1, 0));

            NavMeshPathfinder pathfinder = new(navMesh);

            Assert.Throws<ArgumentOutOfRangeException>(() =>
            {
                pathfinder.TryFindPath(
                    startTriangle,
                    goalTriangle,
                    out _);
            });
        }


        // =====================================================
        // Corridor lifetime
        // =====================================================

        [Fact]
        public void NavMeshPathCorridor_Dispose_CanBeCalledMultipleTimes()
        {
            using NavMesh navMesh = CreateNavMesh(
                new[]
                {
                Center(0f, 0f),
                Center(10f, 0f)
                },
                Link(0, 0, 1, 0));

            NavMeshPathfinder pathfinder = new(navMesh);

            Assert.True(pathfinder.TryFindPath(
                0,
                1,
                out NavMeshPathCorridor corridor));

            corridor.Dispose();

            // Повторное освобождение не должно приводить
            // к повторному возврату массивов.
            corridor.Dispose();

            Assert.Throws<ObjectDisposedException>(() =>
            {
                _ = corridor.Triangles.Length;
            });

            Assert.Throws<ObjectDisposedException>(() =>
            {
                _ = corridor.Transitions.Length;
            });
        }


        // =====================================================
        // Assertions
        // =====================================================

        private static void AssertTransition(
            NavMeshTransition actual,
            int expectedTriangleA,
            int expectedEdgeA,
            int expectedTriangleB,
            int expectedEdgeB)
        {
            Assert.Equal(expectedTriangleA, actual.TriangleA);
            Assert.Equal(expectedEdgeA, actual.EdgeA);

            Assert.Equal(expectedTriangleB, actual.TriangleB);
            Assert.Equal(expectedEdgeB, actual.EdgeB);
        }


        // =====================================================
        // Test geometry
        // =====================================================

        private static Vector3 Center(float x, float z)
        {
            return new Vector3(x, 0f, z);
        }


        private static NavMeshTriangleConnection Link(
            int triangleA,
            byte edgeA,
            int triangleB,
            byte edgeB)
        {
            return new NavMeshTriangleConnection
            {
                TriangleA = triangleA,
                EdgeA = edgeA,

                TriangleB = triangleB,
                EdgeB = edgeB
            };
        }


        // =====================================================
        // NavMesh factory
        // =====================================================

        private static NavMesh CreateNavMesh(
            Vector3[] triangleCenters,
            params NavMeshTriangleConnection[] connections)
        {
            int triangleCount = triangleCenters.Length;
            int vertexCount = checked(triangleCount * 3);
            int connectionCount = connections.Length;

            TracedContourVertex[] vertices =
                ArrayPool<TracedContourVertex>.Shared.Rent(
                    vertexCount);

            NavMeshTriangle[] triangles =
                ArrayPool<NavMeshTriangle>.Shared.Rent(
                    triangleCount);

            NavMeshTriangleConnection[] connectionBuffer =
                connectionCount > 0
                    ? ArrayPool<NavMeshTriangleConnection>.Shared.Rent(
                        connectionCount)
                    : Array.Empty<NavMeshTriangleConnection>();

            try
            {
                // Создаём независимые треугольники.
                // Их смежность определяется Connections.
                for (int i = 0; i < triangleCount; i++)
                {
                    Vector3 center = triangleCenters[i];

                    int firstVertex = i * 3;

                    vertices[firstVertex] = CreateVertex(
                        center + new Vector3(-1f, 0f, -1f));

                    vertices[firstVertex + 1] = CreateVertex(
                        center + new Vector3(2f, 0f, -1f));

                    vertices[firstVertex + 2] = CreateVertex(
                        center + new Vector3(-1f, 0f, 2f));

                    triangles[i] = new NavMeshTriangle
                    {
                        A = firstVertex,
                        B = firstVertex + 1,
                        C = firstVertex + 2
                    };
                }

                if (connectionCount > 0)
                {
                    Array.Copy(
                        connections,
                        connectionBuffer,
                        connectionCount);
                }

                NavMeshData data = new(
                    vertices,
                    triangles,
                    Array.Empty<NavMeshRegionRange>(),
                    connectionBuffer,
                    vertexCount,
                    triangleCount,
                    0,
                    connectionCount);

                // Передаём владение буферами NavMeshData.
                vertices = null;
                triangles = null;
                connectionBuffer = null;

                try
                {
                    return new NavMesh(data);
                }
                catch
                {
                    data.Dispose();
                    throw;
                }
            }
            finally
            {
                ReturnBuffer(vertices);
                ReturnBuffer(triangles);
                ReturnBuffer(connectionBuffer);
            }
        }


        private static TracedContourVertex CreateVertex(
            Vector3 position)
        {
            return new TracedContourVertex
            {
                Position = position,
                GridX = 0,
                GridZ = 0
            };
        }


        private static void ReturnBuffer<T>(T[] buffer)
        {
            if (buffer != null && buffer.Length > 0)
            {
                ArrayPool<T>.Shared.Return(buffer);
            }
        }
    }
}
