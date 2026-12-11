using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Approximation.Models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Tracer.Meta;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Tracer.Models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Treangulate;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Treangulate.Models;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Tests
{
    public sealed class NavMeshTriangulatorConnectionsTests
    {
        [Fact]
        public void Build_QuadContour_CreatesOneInternalConnection()
        {
            ContoursMap source = CreateContoursMap(
                new ContourDefinition(
                    1,
                    new[]
                    {
                    new Vector3(0, 0, 0),
                    new Vector3(0, 0, 1),
                    new Vector3(1, 0, 1),
                    new Vector3(1, 0, 0)
                    }));

            using NavMeshMap result = NavMeshTriangulator.Build(source);

            Assert.Equal(2, result.TriangleCount);
            Assert.Equal(1, result.RegionCount);

            // Два треугольника имеют одно общее внутреннее ребро.
            Assert.Equal(1, result.ConnectionCount);

            AssertInternalConnectionsCoverAllSharedEdges(result);
        }

        [Fact]
        public void Build_Convex60VertexContour_Creates57InternalConnections()
        {
            const int vertexCount = 60;
            const float radius = 10f;

            Vector3[] vertices = new Vector3[vertexCount];

            for (int i = 0; i < vertexCount; i++)
            {
                double angle = 2.0 * Math.PI * i / vertexCount;

                vertices[i] = new Vector3(
                    radius * (float)Math.Cos(angle),
                    0f,
                    radius * (float)Math.Sin(angle));
            }

            ContoursMap source = CreateContoursMap(
                new ContourDefinition(1, vertices));

            using NavMeshMap result = NavMeshTriangulator.Build(source);

            // Для простого выпуклого многоугольника:
            // TriangleCount = VertexCount - 2.
            // InternalConnectionCount = TriangleCount - 1.
            Assert.Equal(58, result.TriangleCount);
            Assert.Equal(57, result.ConnectionCount);

            AssertInternalConnectionsCoverAllSharedEdges(result);
        }

        [Fact]
        public void Build_AdjacentRegions_CreatesInternalAndCrossRegionConnections()
        {
            Vector3[] leftRegion =
            {
            new(0, 0, 0),
            new(0, 0, 1),
            new(1, 0, 1),
            new(1, 0, 0)
        };

            Vector3[] rightRegion =
            {
            new(1, 0, 0),
            new(1, 0, 1),
            new(2, 0, 1),
            new(2, 0, 0)
        };

            // Граничные грани:
            // FaceA = 2: правая сторона первой области.
            // FaceB = 4: левая сторона второй области.
            ContourBoundaryConnection[] boundaryConnections =
            {
            new()
            {
                FaceA = 2,
                FaceB = 4
            }
        };

            ContoursMap source = CreateContoursMap(
                new[]
                {
                new ContourDefinition(1, leftRegion),
                new ContourDefinition(2, rightRegion)
                },
                boundaryConnections);

            using NavMeshMap result = NavMeshTriangulator.Build(source);

            Assert.Equal(2, result.RegionCount);
            Assert.Equal(4, result.TriangleCount);

            // 2 внутренние связи (по одной в каждом регионе)
            // + 1 связь между соседними регионами.
            Assert.Equal(3, result.ConnectionCount);

            int internalConnectionCount = 0;
            int crossRegionConnectionCount = 0;

            NavMeshTriangleConnection crossRegionConnection = default;

            for (int i = 0; i < result.ConnectionCount; i++)
            {
                NavMeshTriangleConnection connection =
                    result.Connections[i];

                int regionA = GetTriangleRegion(
                    result,
                    connection.TriangleA);

                int regionB = GetTriangleRegion(
                    result,
                    connection.TriangleB);

                if (regionA == regionB)
                {
                    internalConnectionCount++;
                }
                else
                {
                    crossRegionConnectionCount++;
                    crossRegionConnection = connection;
                }
            }

            Assert.Equal(2, internalConnectionCount);
            Assert.Equal(1, crossRegionConnectionCount);

            // Проверяем внутренние связи отдельно.
            AssertInternalConnectionsCoverAllSharedEdges(result);

            // Проверяем, что связь между регионами соединяет
            // геометрически совпадающие граничные рёбра.
            AssertSameGeometricEdge(
                result,
                crossRegionConnection);
        }

        private static void AssertInternalConnectionsCoverAllSharedEdges(
            NavMeshMap map)
        {
            // Собираем все рёбра треугольников.
            // Для каждого ребра запоминаем владельцев:
            // TriangleIndex + EdgeIndex.
            Dictionary<(int A, int B), List<(int Triangle, int Edge)>> edgeOwners =
                new();

            for (int triangleIndex = 0;
                 triangleIndex < map.TriangleCount;
                 triangleIndex++)
            {
                NavMeshTriangle triangle =
                    map.Triangles[triangleIndex];

                AddEdge(
                    edgeOwners,
                    triangle.A,
                    triangle.B,
                    triangleIndex,
                    0);

                AddEdge(
                    edgeOwners,
                    triangle.B,
                    triangle.C,
                    triangleIndex,
                    1);

                AddEdge(
                    edgeOwners,
                    triangle.C,
                    triangle.A,
                    triangleIndex,
                    2);
            }

            // Внутреннее ребро должно принадлежать ровно двум треугольникам.
            HashSet<(int A, int B)> expectedInternalEdges = new();

            foreach (var pair in edgeOwners)
            {
                Assert.InRange(pair.Value.Count, 1, 2);

                if (pair.Value.Count == 2)
                    expectedInternalEdges.Add(pair.Key);
            }

            HashSet<(int A, int B)> actualInternalEdges = new();

            for (int i = 0; i < map.ConnectionCount; i++)
            {
                NavMeshTriangleConnection connection =
                    map.Connections[i];

                Assert.NotEqual(
                    connection.TriangleA,
                    connection.TriangleB);

                int regionA = GetTriangleRegion(
                    map,
                    connection.TriangleA);

                int regionB = GetTriangleRegion(
                    map,
                    connection.TriangleB);

                // Здесь проверяем только связи внутри одного региона.
                // Межрегиональные связи имеют отдельную проверку.
                if (regionA != regionB)
                    continue;

                Assert.InRange(
                    connection.TriangleA,
                    0,
                    map.TriangleCount - 1);

                Assert.InRange(
                    connection.TriangleB,
                    0,
                    map.TriangleCount - 1);

                var edgeA = GetTriangleEdge(
                    map.Triangles[connection.TriangleA],
                    connection.EdgeA);

                var edgeB = GetTriangleEdge(
                    map.Triangles[connection.TriangleB],
                    connection.EdgeB);

                // Оба конца связи должны указывать на одно общее ребро.
                Assert.Equal(edgeA, edgeB);

                Assert.True(
                    edgeOwners.TryGetValue(edgeA, out var owners),
                    $"Connection references unknown edge {edgeA}.");

                Assert.Equal(2, owners.Count);

                Assert.Contains(
                    (connection.TriangleA, (int)connection.EdgeA),
                    owners);

                Assert.Contains(
                    (connection.TriangleB, (int)connection.EdgeB),
                    owners);

                // Одно внутреннее ребро не должно иметь несколько связей.
                Assert.True(
                    actualInternalEdges.Add(edgeA),
                    $"Internal edge {edgeA} has duplicate connections.");
            }

            // Каждое общее ребро должно иметь ровно одну связь.
            Assert.Equal(
                expectedInternalEdges.Count,
                actualInternalEdges.Count);

            Assert.True(
                expectedInternalEdges.SetEquals(actualInternalEdges),
                "Some shared triangle edges do not have NavMesh connections.");
        }

        private static void AddEdge(
            Dictionary<(int A, int B), List<(int Triangle, int Edge)>> edgeOwners,
            int vertexA,
            int vertexB,
            int triangleIndex,
            int edgeIndex)
        {
            var key = NormalizeEdge(vertexA, vertexB);

            if (!edgeOwners.TryGetValue(key, out var owners))
            {
                owners = new List<(int Triangle, int Edge)>();
                edgeOwners.Add(key, owners);
            }

            owners.Add((triangleIndex, edgeIndex));
        }

        private static (int A, int B) GetTriangleEdge(
            NavMeshTriangle triangle,
            byte edgeIndex)
        {
            return edgeIndex switch
            {
                0 => NormalizeEdge(triangle.A, triangle.B),
                1 => NormalizeEdge(triangle.B, triangle.C),
                2 => NormalizeEdge(triangle.C, triangle.A),

                _ => throw new ArgumentOutOfRangeException(nameof(edgeIndex))
            };
        }

        private static (int A, int B) NormalizeEdge(int a, int b)
        {
            return a <= b ? (a, b) : (b, a);
        }

        private static int GetTriangleRegion(
            NavMeshMap map,
            int triangleIndex)
        {
            for (int i = 0; i < map.RegionCount; i++)
            {
                NavMeshRegionRange region = map.Regions[i];

                int end = region.FirstTriangle + region.TriangleCount;

                if (triangleIndex >= region.FirstTriangle &&
                    triangleIndex < end)
                {
                    return i;
                }
            }

            throw new InvalidOperationException(
                $"Triangle {triangleIndex} does not belong to any region.");
        }

        private static void AssertSameGeometricEdge(
            NavMeshMap map,
            NavMeshTriangleConnection connection)
        {
            var edgeA = GetTriangleEdge(
                map.Triangles[connection.TriangleA],
                connection.EdgeA);

            var edgeB = GetTriangleEdge(
                map.Triangles[connection.TriangleB],
                connection.EdgeB);

            Vector3 a0 = map.Vertices[edgeA.A].Position;
            Vector3 a1 = map.Vertices[edgeA.B].Position;

            Vector3 b0 = map.Vertices[edgeB.A].Position;
            Vector3 b1 = map.Vertices[edgeB.B].Position;

            bool sameDirection =
                SameXZ(a0, b0) && SameXZ(a1, b1);

            bool oppositeDirection =
                SameXZ(a0, b1) && SameXZ(a1, b0);

            Assert.True(
                sameDirection || oppositeDirection,
                "Cross-region connection does not join geometrically matching edges.");
        }

        private static bool SameXZ(Vector3 a, Vector3 b)
        {
            const float epsilon = 0.0001f;

            return MathF.Abs(a.X - b.X) <= epsilon &&
                   MathF.Abs(a.Z - b.Z) <= epsilon;
        }

        private static ContoursMap CreateContoursMap(
            ContourDefinition definition,
            ContourBoundaryConnection[] connections = null)
        {
            return CreateContoursMap(
                new[] { definition },
                connections);
        }

        private static ContoursMap CreateContoursMap(
            ContourDefinition[] definitions,
            ContourBoundaryConnection[] connections = null)
        {
            List<TracedContourVertex> vertices = new();
            ContourBoundaryContourRange[] contours =
                new ContourBoundaryContourRange[definitions.Length];

            ContourBoundaryRegionRange[] regions =
                new ContourBoundaryRegionRange[definitions.Length];

            for (int i = 0; i < definitions.Length; i++)
            {
                ContourDefinition definition = definitions[i];

                int firstVertex = vertices.Count;

                foreach (Vector3 position in definition.Vertices)
                {
                    vertices.Add(new TracedContourVertex
                    {
                        Position = position
                    });
                }

                contours[i] = new ContourBoundaryContourRange
                {
                    Type = TracedContourType.Outer,
                    FirstVertex = firstVertex,
                    VertexCount = definition.Vertices.Length
                };

                // В этих тестах одному региону соответствует один Outer contour.
                regions[i] = new ContourBoundaryRegionRange
                {
                    RegionId = definition.RegionId,
                    FirstContour = i,
                    ContourCount = 1
                };
            }

            connections ??= Array.Empty<ContourBoundaryConnection>();

            return new ContoursMap
            {
                Vertices = vertices.ToArray(),
                VertexCount = vertices.Count,

                Contours = contours,
                ContourCount = contours.Length,

                Regions = regions,
                RegionCount = regions.Length,

                Connections = connections,
                ConnectionCount = connections.Length
            };
        }

        private readonly record struct ContourDefinition(
            int RegionId,
            Vector3[] Vertices);
    }
}
