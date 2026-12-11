using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Tracer.Models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Treangulate.Models;
using GameServer.Navigation.NavigationMesh;
using GameServer.Navigation.NavigationMesh.Data;
using GameServer.Navigation.NavigationMesh.Query.PathFinder.Model;
using GameServer.Navigation.NavigationMesh.Query.PortalBuilder;
using GameServer.Navigation.NavigationMesh.Query.PortalBuilder.Models;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using static GameServer.Navigation.NavigationMesh.Query.PathFinder.Model.NavMeshPathCorridor;

namespace GameServer.Tests
{

    public sealed class NavMeshPortalBuilderTests
    {
        // =====================================================
        // Single triangle
        // =====================================================

        [Fact]
        public void Build_SingleTriangle_ReturnsStartAndGoalPortals()
        {
            using NavMesh navMesh = CreateNavMesh(
                Triangle(
                    new Vector3(0f, 0f, 0f),
                    new Vector3(10f, 0f, 0f),
                    new Vector3(0f, 0f, 10f)));

            using NavMeshPathCorridor corridor =
                CreateCorridor(new[] { 0 });

            Vector3 start = new(1f, 0f, 1f);
            Vector3 goal = new(5f, 0f, 5f);

            using NavMeshPortalSequence result =
                NavMeshPortalBuilder.Build(
                    navMesh,
                    corridor,
                    start,
                    goal);

            Assert.Equal(2, result.Count);

            ReadOnlySpan<NavMeshPortal> portals = result.Portals;

            // Start.
            Assert.Equal(start, portals[0].EdgeStart);
            Assert.Equal(start, portals[0].EdgeEnd);

            // Goal.
            Assert.Equal(goal, portals[1].EdgeStart);
            Assert.Equal(goal, portals[1].EdgeEnd);
        }


        // =====================================================
        // Single transition
        // =====================================================

        [Fact]
        public void Build_SingleTransition_CreatesCorrectPortal()
        {
            using NavMesh navMesh = CreateNavMeshWithConnections(
                new[]
                {
                Triangle(
                    new Vector3(0f, 0f, 0f),
                    new Vector3(10f, 0f, 0f),
                    new Vector3(0f, 0f, 10f)),

                Triangle(
                    new Vector3(10f, 0f, 0f),
                    new Vector3(10f, 0f, 10f),
                    new Vector3(20f, 0f, 0f))
                },
                Link(0, 0, 1, 2));

            using NavMeshPathCorridor corridor =
                CreateCorridor(
                    new[] { 0, 1 },
                    Transition(0, 0, 1, 2));

            Vector3 start = new(1f, 0f, 1f);
            Vector3 goal = new(15f, 0f, 1f);

            using NavMeshPortalSequence result =
                NavMeshPortalBuilder.Build(
                    navMesh,
                    corridor,
                    start,
                    goal);

            Assert.Equal(3, result.Count);

            ReadOnlySpan<NavMeshPortal> portals = result.Portals;

            // Start.
            Assert.Equal(start, portals[0].EdgeStart);
            Assert.Equal(start, portals[0].EdgeEnd);

            // Triangle 0, Edge 0 = A-B.
            Assert.Equal(
                new Vector3(0f, 0f, 0f),
                portals[1].EdgeStart);

            Assert.Equal(
                new Vector3(10f, 0f, 0f),
                portals[1].EdgeEnd);

            // Goal.
            Assert.Equal(goal, portals[2].EdgeStart);
            Assert.Equal(goal, portals[2].EdgeEnd);
        }


        // =====================================================
        // Multiple transitions
        // =====================================================

        [Fact]
        public void Build_MultipleTransitions_PreservesPortalOrder()
        {
            using NavMesh navMesh = CreateNavMeshWithConnections(
                new[]
                {
                Triangle(
                    new Vector3(0f, 0f, 0f),
                    new Vector3(10f, 0f, 0f),
                    new Vector3(0f, 0f, 10f)),

                Triangle(
                    new Vector3(20f, 1f, 0f),
                    new Vector3(30f, 1f, 0f),
                    new Vector3(20f, 1f, 10f)),

                Triangle(
                    new Vector3(40f, 2f, 0f),
                    new Vector3(50f, 2f, 0f),
                    new Vector3(40f, 2f, 10f))
                },
                Link(0, 1, 1, 2),
                Link(1, 0, 2, 1));

            using NavMeshPathCorridor corridor =
                CreateCorridor(
                    new[] { 0, 1, 2 },
                    Transition(0, 1, 1, 2),
                    Transition(1, 0, 2, 1));

            Vector3 start = new(1f, 0f, 1f);
            Vector3 goal = new(45f, 2f, 2f);

            using NavMeshPortalSequence result =
                NavMeshPortalBuilder.Build(
                    navMesh,
                    corridor,
                    start,
                    goal);

            Assert.Equal(4, result.Count);

            ReadOnlySpan<NavMeshPortal> portals = result.Portals;

            // Portal 0: Start.
            Assert.Equal(start, portals[0].EdgeStart);
            Assert.Equal(start, portals[0].EdgeEnd);

            // Portal 1: Triangle 0, Edge 1 = B-C.
            Assert.Equal(
                new Vector3(10f, 0f, 0f),
                portals[1].EdgeStart);

            Assert.Equal(
                new Vector3(0f, 0f, 10f),
                portals[1].EdgeEnd);

            // Portal 2: Triangle 1, Edge 0 = A-B.
            Assert.Equal(
                new Vector3(20f, 1f, 0f),
                portals[2].EdgeStart);

            Assert.Equal(
                new Vector3(30f, 1f, 0f),
                portals[2].EdgeEnd);

            // Portal 3: Goal.
            Assert.Equal(goal, portals[3].EdgeStart);
            Assert.Equal(goal, portals[3].EdgeEnd);
        }


        // =====================================================
        // Selected transition edge
        // =====================================================

        [Fact]
        public void Build_UsesSelectedTransitionEdge()
        {
            using NavMesh navMesh = CreateNavMeshWithConnections(
                new[]
                {
                Triangle(
                    new Vector3(0f, 0f, 0f),
                    new Vector3(10f, 0f, 0f),
                    new Vector3(0f, 0f, 10f)),

                Triangle(
                    new Vector3(20f, 0f, 0f),
                    new Vector3(30f, 0f, 0f),
                    new Vector3(20f, 0f, 10f))
                },
                Link(0, 1, 1, 2));

            // Намеренно выбираем Edge 1.
            using NavMeshPathCorridor corridor =
                CreateCorridor(
                    new[] { 0, 1 },
                    Transition(0, 1, 1, 2));

            using NavMeshPortalSequence result =
                NavMeshPortalBuilder.Build(
                    navMesh,
                    corridor,
                    Vector3.Zero,
                    new Vector3(5f, 0f, 5f));

            Assert.Equal(3, result.Count);

            NavMeshPortal portal = result.Portals[1];

            // Edge 1 = B-C.
            Assert.Equal(
                new Vector3(10f, 0f, 0f),
                portal.EdgeStart);

            Assert.Equal(
                new Vector3(0f, 0f, 10f),
                portal.EdgeEnd);

            // Проверяем, что Edge 0 (A-B) не использовался.
            Assert.NotEqual(
                new Vector3(0f, 0f, 0f),
                portal.EdgeStart);
        }


        // =====================================================
        // Invalid corridor
        // =====================================================

        [Fact]
        public void Build_InvalidCorridor_Throws()
        {
            using NavMesh navMesh = CreateNavMesh(
                Triangle(
                    Vector3.Zero,
                    new Vector3(10f, 0f, 0f),
                    new Vector3(0f, 0f, 10f)),

                Triangle(
                    new Vector3(20f, 0f, 0f),
                    new Vector3(30f, 0f, 0f),
                    new Vector3(20f, 0f, 10f)));

            // Два треугольника, но переходов нет.
            using NavMeshPathCorridor corridor =
                CreateCorridor(new[] { 0, 1 });

            Assert.Throws<InvalidOperationException>(() =>
            {
                NavMeshPortalBuilder.Build(
                    navMesh,
                    corridor,
                    Vector3.Zero,
                    Vector3.One);
            });
        }


        // =====================================================
        // Invalid transition order
        // =====================================================

        [Fact]
        public void Build_TransitionDoesNotMatchCorridor_Throws()
        {
            using NavMesh navMesh = CreateNavMesh(
                Triangle(
                    Vector3.Zero,
                    new Vector3(10f, 0f, 0f),
                    new Vector3(0f, 0f, 10f)),

                Triangle(
                    new Vector3(20f, 0f, 0f),
                    new Vector3(30f, 0f, 0f),
                    new Vector3(20f, 0f, 10f)));

            using NavMeshPathCorridor corridor =
                CreateCorridor(
                    new[] { 0, 1 },
                    Transition(1, 0, 0, 1));

            Assert.Throws<InvalidOperationException>(() =>
            {
                NavMeshPortalBuilder.Build(
                    navMesh,
                    corridor,
                    Vector3.Zero,
                    Vector3.One);
            });
        }


        // =====================================================
        // Null arguments
        // =====================================================

        [Fact]
        public void Build_NullNavMesh_Throws()
        {
            using NavMeshPathCorridor corridor =
                CreateCorridor(new[] { 0 });

            Assert.Throws<ArgumentNullException>(() =>
            {
                NavMeshPortalBuilder.Build(
                    null!,
                    corridor,
                    Vector3.Zero,
                    Vector3.One);
            });
        }


        [Fact]
        public void Build_NullCorridor_Throws()
        {
            using NavMesh navMesh = CreateNavMesh(
                Triangle(
                    Vector3.Zero,
                    new Vector3(10f, 0f, 0f),
                    new Vector3(0f, 0f, 10f)));

            Assert.Throws<ArgumentNullException>(() =>
            {
                NavMeshPortalBuilder.Build(
                    navMesh,
                    null!,
                    Vector3.Zero,
                    Vector3.One);
            });
        }


        // =====================================================
        // Portal sequence lifetime
        // =====================================================

        [Fact]
        public void PortalSequence_Dispose_CanBeCalledMultipleTimes()
        {
            using NavMesh navMesh = CreateNavMesh(
                Triangle(
                    Vector3.Zero,
                    new Vector3(10f, 0f, 0f),
                    new Vector3(0f, 0f, 10f)));

            using NavMeshPathCorridor corridor =
                CreateCorridor(new[] { 0 });

            NavMeshPortalSequence result =
                NavMeshPortalBuilder.Build(
                    navMesh,
                    corridor,
                    Vector3.Zero,
                    Vector3.One);

            result.Dispose();
            result.Dispose();

            Assert.Throws<ObjectDisposedException>(() =>
            {
                GetPortalCount(result);
            });
        }


        private static int GetPortalCount(
            NavMeshPortalSequence sequence)
        {
            return sequence.Portals.Length;
        }


        // =====================================================
        // Test helpers
        // =====================================================

        private static Vector3[] Triangle(
            Vector3 a,
            Vector3 b,
            Vector3 c)
        {
            return new[] { a, b, c };
        }


        private static NavMeshTransition Transition(
            int triangleA,
            byte edgeA,
            int triangleB,
            byte edgeB)
        {
            return new NavMeshTransition
            {
                TriangleA = triangleA,
                EdgeA = edgeA,
                TriangleB = triangleB,
                EdgeB = edgeB
            };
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
        // Corridor factory
        // =====================================================

        private static NavMeshPathCorridor CreateCorridor(
            int[] triangleIndices,
            params NavMeshTransition[] transitions)
        {
            ArgumentNullException.ThrowIfNull(triangleIndices);
            ArgumentNullException.ThrowIfNull(transitions);

            if (triangleIndices.Length == 0)
                throw new ArgumentException(
                    "At least one triangle is required.",
                    nameof(triangleIndices));

            int[]? triangleBuffer = null;
            NavMeshTransition[]? transitionBuffer = null;

            try
            {
                triangleBuffer = ArrayPool<int>.Shared.Rent(
                    triangleIndices.Length);

                transitionBuffer = ArrayPool<NavMeshTransition>.Shared.Rent(
                    Math.Max(1, transitions.Length));

                Array.Copy(
                    triangleIndices,
                    triangleBuffer,
                    triangleIndices.Length);

                Array.Copy(
                    transitions,
                    transitionBuffer,
                    transitions.Length);

                NavMeshPathCorridor corridor = new(
                    triangleBuffer,
                    triangleIndices.Length,
                    transitionBuffer,
                    transitions.Length);

                // Передаём владение буферами коридору.
                triangleBuffer = null;
                transitionBuffer = null;

                return corridor;
            }
            finally
            {
                if (triangleBuffer is not null)
                    ArrayPool<int>.Shared.Return(triangleBuffer);

                if (transitionBuffer is not null)
                    ArrayPool<NavMeshTransition>.Shared.Return(
                        transitionBuffer);
            }
        }


        // =====================================================
        // NavMesh factory
        // =====================================================

        private static NavMesh CreateNavMesh(
            params Vector3[][] triangleVertices)
        {
            return CreateNavMeshInternal(
                triangleVertices,
                Array.Empty<NavMeshTriangleConnection>());
        }


        private static NavMesh CreateNavMeshWithConnections(
            Vector3[][] triangleVertices,
            params NavMeshTriangleConnection[] connections)
        {
            return CreateNavMeshInternal(
                triangleVertices,
                connections);
        }


        private static NavMesh CreateNavMeshInternal(
            Vector3[][] triangleVertices,
            NavMeshTriangleConnection[] triangleConnections)
        {
            ArgumentNullException.ThrowIfNull(triangleVertices);
            ArgumentNullException.ThrowIfNull(triangleConnections);

            if (triangleVertices.Length == 0)
                throw new ArgumentException(
                    "At least one triangle is required.",
                    nameof(triangleVertices));

            int triangleCount = triangleVertices.Length;
            int vertexCount = checked(triangleCount * 3);
            int connectionCount = triangleConnections.Length;

            TracedContourVertex[]? vertices = null;
            NavMeshTriangle[]? triangles = null;
            NavMeshRegionRange[]? regions = null;
            NavMeshTriangleConnection[]? connections = null;

            try
            {
                vertices = ArrayPool<TracedContourVertex>.Shared.Rent(
                    vertexCount);

                triangles = ArrayPool<NavMeshTriangle>.Shared.Rent(
                    triangleCount);

                regions = ArrayPool<NavMeshRegionRange>.Shared.Rent(1);

                connections = ArrayPool<NavMeshTriangleConnection>.Shared.Rent(
                    Math.Max(1, connectionCount));

                int vertexIndex = 0;

                for (int i = 0; i < triangleCount; i++)
                {
                    Vector3[] triangle = triangleVertices[i];

                    if (triangle is null || triangle.Length != 3)
                    {
                        throw new ArgumentException(
                            $"Triangle at index {i} must contain exactly 3 vertices.",
                            nameof(triangleVertices));
                    }

                    vertices[vertexIndex] = new TracedContourVertex
                    {
                        Position = triangle[0],
                        GridX = 0,
                        GridZ = 0
                    };

                    vertices[vertexIndex + 1] = new TracedContourVertex
                    {
                        Position = triangle[1],
                        GridX = 0,
                        GridZ = 0
                    };

                    vertices[vertexIndex + 2] = new TracedContourVertex
                    {
                        Position = triangle[2],
                        GridX = 0,
                        GridZ = 0
                    };

                    triangles[i] = new NavMeshTriangle
                    {
                        A = vertexIndex,
                        B = vertexIndex + 1,
                        C = vertexIndex + 2
                    };

                    vertexIndex += 3;
                }

                Array.Copy(
                    triangleConnections,
                    connections,
                    connectionCount);

                NavMeshData data = new NavMeshData(
                    vertices,
                    triangles,
                    regions,
                    connections,
                    vertexCount,
                    triangleCount,
                    0,
                    connectionCount);

                // Теперь NavMeshData владеет всеми четырьмя буферами.
                vertices = null;
                triangles = null;
                regions = null;
                connections = null;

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
                if (vertices is not null)
                    ArrayPool<TracedContourVertex>.Shared.Return(vertices);

                if (triangles is not null)
                    ArrayPool<NavMeshTriangle>.Shared.Return(triangles);

                if (regions is not null)
                    ArrayPool<NavMeshRegionRange>.Shared.Return(regions);

                if (connections is not null)
                    ArrayPool<NavMeshTriangleConnection>.Shared.Return(
                        connections);
            }
        }
    }
}
