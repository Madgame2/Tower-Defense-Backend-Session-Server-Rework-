using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Tracer.Models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Treangulate.Models;
using GameServer.Navigation.Core.Tiles;
using GameServer.Navigation.NavigationMesh;
using GameServer.Navigation.NavigationMesh.Data;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Tests
{
    public sealed class NavMeshQueryTests
    {
        // =====================================================
        // Basic point location
        // =====================================================

        [Fact]
        public void TryFindContainingTriangle_PointInside_ReturnsTrue()
        {
            using NavMesh navMesh = CreateNavMesh(
                Triangle(0f, 0f));

            NavigationTile tile = CreateTile(navMesh);

            Vector3 position = new(2f, 0f, 2f);

            bool result = tile.Query.TryFindContainingTriangle(
                navMesh,
                position,
                out int triangleIndex);

            Assert.True(result);
            Assert.Equal(0, triangleIndex);
        }


        [Fact]
        public void TryFindContainingTriangle_PointOutside_ReturnsFalse()
        {
            using NavMesh navMesh = CreateNavMesh(
                Triangle(0f, 0f));

            NavigationTile tile = CreateTile(navMesh);

            Vector3 position = new(20f, 0f, 20f);

            bool result = tile.Query.TryFindContainingTriangle(
                navMesh,
                position,
                out int triangleIndex);

            Assert.False(result);
            Assert.Equal(-1, triangleIndex);
        }


        [Fact]
        public void TryFindContainingTriangle_PointOnEdge_ReturnsTrue()
        {
            using NavMesh navMesh = CreateNavMesh(
                Triangle(0f, 0f));

            NavigationTile tile = CreateTile(navMesh);

            // Точка находится на ребре A-B.
            Vector3 position = new(5f, 0f, 0f);

            bool result = tile.Query.TryFindContainingTriangle(
                navMesh,
                position,
                out int triangleIndex);

            Assert.True(result);
            Assert.Equal(0, triangleIndex);
        }


        // =====================================================
        // Multiple surfaces
        // =====================================================

        [Fact]
        public void TryFindContainingTriangle_OverlappingSurfaces_ReturnsNearestByHeight()
        {
            using NavMesh navMesh = CreateNavMesh(
                Triangle(0f, 0f),
                Triangle(0f, 10f));

            NavigationTile tile = CreateTile(navMesh);

            // XZ находится внутри обоих треугольников.
            // По высоте точка ближе ко второму.
            Vector3 position = new(2f, 8.5f, 2f);

            bool result = tile.Query.TryFindContainingTriangle(
                navMesh,
                position,
                3f,
                out int triangleIndex);

            Assert.True(result);
            Assert.Equal(1, triangleIndex);
        }


        [Fact]
        public void TryFindContainingTriangle_OutsideVerticalTolerance_ReturnsFalse()
        {
            using NavMesh navMesh = CreateNavMesh(
                Triangle(0f, 0f));

            NavigationTile tile = CreateTile(navMesh);

            Vector3 position = new(2f, 5f, 2f);

            bool result = tile.Query.TryFindContainingTriangle(
                navMesh,
                position,
                2f,
                out int triangleIndex);

            Assert.False(result);
            Assert.Equal(-1, triangleIndex);
        }


        [Fact]
        public void TryFindContainingTriangle_NoVerticalLimit_FindsSurface()
        {
            using NavMesh navMesh = CreateNavMesh(
                Triangle(0f, 0f));

            NavigationTile tile = CreateTile(navMesh);

            Vector3 position = new(2f, 100f, 2f);

            bool result = tile.Query.TryFindContainingTriangle(
                navMesh,
                position,
                out int triangleIndex);

            Assert.True(result);
            Assert.Equal(0, triangleIndex);
        }


        // =====================================================
        // BVH
        // =====================================================

        [Fact]
        public void TryFindContainingTriangle_MultipleTriangles_ReturnsCorrectTriangle()
        {
            const int triangleCount = 32;

            Vector3[][] triangles = CreateSeparatedTriangles(
                triangleCount);

            using NavMesh navMesh = CreateNavMesh(triangles);

            NavigationTile tile = CreateTile(navMesh);

            const int expectedTriangle = 23;

            float x = expectedTriangle * 20f;

            Vector3 position = new(
                x + 2f,
                0f,
                2f);

            bool result = tile.Query.TryFindContainingTriangle(
                navMesh,
                position,
                out int triangleIndex);

            Assert.True(navMesh.TriangleIndex.NodeCount > 1);

            Assert.True(result);
            Assert.Equal(expectedTriangle, triangleIndex);
        }


        [Fact]
        public void TryFindContainingTriangle_FarOutsideBvhBounds_ReturnsFalse()
        {
            Vector3[][] triangles = CreateSeparatedTriangles(32);

            using NavMesh navMesh = CreateNavMesh(triangles);

            NavigationTile tile = CreateTile(navMesh);

            Vector3 position = new(
                100000f,
                0f,
                100000f);

            bool result = tile.Query.TryFindContainingTriangle(
                navMesh,
                position,
                out int triangleIndex);

            Assert.False(result);
            Assert.Equal(-1, triangleIndex);
        }


        // =====================================================
        // Fallback without BVH
        // =====================================================

        [Fact]
        public void TryFindContainingTriangle_WithoutSpatialIndex_UsesFullScan()
        {
            Vector3[][] triangles = CreateSeparatedTriangles(32);

            using NavMesh navMesh = CreateNavMesh(
                triangles,
                buildTriangleIndex: false);

            NavigationTile tile = CreateTile(navMesh);

            Assert.Null(navMesh.TriangleIndex);

            const int expectedTriangle = 23;

            float x = expectedTriangle * 20f;

            Vector3 position = new(
                x + 2f,
                0f,
                2f);

            bool result = tile.Query.TryFindContainingTriangle(
                navMesh,
                position,
                out int triangleIndex);

            Assert.True(result);
            Assert.Equal(expectedTriangle, triangleIndex);
        }


        [Fact]
        public void TryFindContainingTriangle_WithoutSpatialIndex_PointOutside_ReturnsFalse()
        {
            using NavMesh navMesh = CreateNavMesh(
                Triangle(0f, 0f),
                buildTriangleIndex: false);

            NavigationTile tile = CreateTile(navMesh);

            Vector3 position = new(100f, 0f, 100f);

            bool result = tile.Query.TryFindContainingTriangle(
                navMesh,
                position,
                out int triangleIndex);

            Assert.False(result);
            Assert.Equal(-1, triangleIndex);
        }


        // =====================================================
        // Invalid input
        // =====================================================

        [Theory]
        [InlineData(float.NaN, 0f, 0f)]
        [InlineData(0f, float.NaN, 0f)]
        [InlineData(0f, 0f, float.NaN)]
        [InlineData(float.PositiveInfinity, 0f, 0f)]
        [InlineData(0f, float.NegativeInfinity, 0f)]
        public void TryFindContainingTriangle_InvalidPosition_ReturnsFalse(
            float x,
            float y,
            float z)
        {
            using NavMesh navMesh = CreateNavMesh(
                Triangle(0f, 0f));

            NavigationTile tile = CreateTile(navMesh);

            Vector3 position = new(x, y, z);

            bool result = tile.Query.TryFindContainingTriangle(
                navMesh,
                position,
                out int triangleIndex);

            Assert.False(result);
            Assert.Equal(-1, triangleIndex);
        }


        [Theory]
        [InlineData(-1f)]
        [InlineData(float.NaN)]
        [InlineData(float.NegativeInfinity)]
        public void TryFindContainingTriangle_InvalidVerticalTolerance_Throws(
            float maxVerticalDistance)
        {
            using NavMesh navMesh = CreateNavMesh(
                Triangle(0f, 0f));

            NavigationTile tile = CreateTile(navMesh);

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                tile.Query.TryFindContainingTriangle(
                    navMesh,
                    new Vector3(2f, 0f, 2f),
                    maxVerticalDistance,
                    out _));
        }


        // =====================================================
        // Test helpers
        // =====================================================

        private static NavigationTile CreateTile(NavMesh navMesh)
        {
            return new NavigationTile(
                default,
                default);
        }


        private static Vector3[] Triangle(
            float x,
            float y)
        {
            // Прямоугольный треугольник в XZ.
            //
            // A ------- B
            // |       /
            // |     /
            // |   /
            // | /
            // C

            return new[]
            {
            new Vector3(x, y, 0f),
            new Vector3(x + 10f, y, 0f),
            new Vector3(x, y, 10f)
        };
        }


        private static Vector3[][] CreateSeparatedTriangles(int count)
        {
            Vector3[][] result = new Vector3[count][];

            for (int i = 0; i < count; i++)
            {
                result[i] = Triangle(
                    i * 20f,
                    0f);
            }

            return result;
        }

        // Создание NavMesh с BVH.
        private static NavMesh CreateNavMesh(
            params Vector3[][] triangleVertices)
        {
            return CreateNavMesh(
                triangleVertices,
                buildTriangleIndex: true);
        }

        private static NavMesh CreateNavMesh(
    Vector3[] triangleVertices,
    bool buildTriangleIndex)
        {
            return CreateNavMesh(
                new[] { triangleVertices },
                buildTriangleIndex);
        }


        private static NavMesh CreateNavMesh(
            Vector3[][] triangleVertices,
            bool buildTriangleIndex = true)
        {
            int triangleCount = triangleVertices.Length;

            int vertexCount = checked(triangleCount * 3);

            TracedContourVertex[] vertices =
                vertexCount > 0
                    ? ArrayPool<TracedContourVertex>.Shared.Rent(vertexCount)
                    : Array.Empty<TracedContourVertex>();

            NavMeshTriangle[] triangles =
                triangleCount > 0
                    ? ArrayPool<NavMeshTriangle>.Shared.Rent(triangleCount)
                    : Array.Empty<NavMeshTriangle>();

            try
            {
                for (int i = 0; i < triangleCount; i++)
                {
                    if (triangleVertices[i] == null ||
                        triangleVertices[i].Length != 3)
                    {
                        throw new ArgumentException(
                            $"Triangle {i} must contain exactly three vertices.");
                    }

                    int firstVertex = i * 3;

                    vertices[firstVertex] =
                        CreateVertex(triangleVertices[i][0]);

                    vertices[firstVertex + 1] =
                        CreateVertex(triangleVertices[i][1]);

                    vertices[firstVertex + 2] =
                        CreateVertex(triangleVertices[i][2]);

                    triangles[i] = new NavMeshTriangle
                    {
                        A = firstVertex,
                        B = firstVertex + 1,
                        C = firstVertex + 2
                    };
                }

                NavMeshData data = new(
                    vertices,
                    triangles,
                    Array.Empty<NavMeshRegionRange>(),
                    Array.Empty<NavMeshTriangleConnection>(),
                    vertexCount,
                    triangleCount,
                    0,
                    0);

                // Передаём владение буферами NavMeshData.
                vertices = null;
                triangles = null;

                try
                {
                    return new NavMesh(
                        data,
                        buildTriangleIndex);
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
            }
        }


        private static TracedContourVertex CreateVertex(Vector3 position)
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
