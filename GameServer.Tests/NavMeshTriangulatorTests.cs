using System.Buffers;
using System.Numerics;
using Xunit;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Treangulate;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Treangulate.Models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Approximation.Models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Tracer.Meta;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Tracer.Models;

namespace GameServer.Tests.Navigation.CountourGeneration;

public sealed class NavMeshTriangulatorTests
{
    [Fact]
    public void Build_SquareOuterContour_ProducesTwoClockwiseTriangles()
    {
        using ContoursMap source = CreateMap(
            regions: new[] { (RegionId: 0, FirstContour: 0, ContourCount: 1) },
            contours: new[] { (FirstVertex: 0, VertexCount: 4, Type: TracedContourType.Outer) },
            vertices: Square(0f, 0f, 1f, 1f));

        using NavMeshMap mesh = NavMeshTriangulator.Build(source);

        Assert.Equal(4, mesh.VertexCount);
        Assert.Equal(2, mesh.TriangleCount);
        Assert.Equal(1, mesh.RegionCount);
        Assert.Equal(0, mesh.ConnectionCount);

        Assert.Equal(0, mesh.Regions[0].RegionId);
        Assert.Equal(0, mesh.Regions[0].FirstTriangle);
        Assert.Equal(2, mesh.Regions[0].TriangleCount);

        AssertTrianglesValidAndClockwise(mesh);
        Assert.Equal(1.0, CalculateMeshArea(mesh), precision: 6);
    }

    [Fact]
    public void Build_ConcaveOuterContour_TriangulatesWithoutChangingArea()
    {
        Vector3[] vertices =
        {
            new(0f, 0f, 0f),
            new(2f, 0f, 0f),
            new(2f, 0f, 1f),
            new(1f, 0f, 1f),
            new(1f, 0f, 2f),
            new(0f, 0f, 2f)
        };

        using ContoursMap source = CreateMap(
            regions: new[] { (RegionId: 3, FirstContour: 0, ContourCount: 1) },
            contours: new[] { (FirstVertex: 0, VertexCount: 6, Type: TracedContourType.Outer) },
            vertices: vertices);

        using NavMeshMap mesh = NavMeshTriangulator.Build(source);

        Assert.Equal(4, mesh.TriangleCount);
        Assert.Equal(4, mesh.Regions[0].TriangleCount);
        AssertTrianglesValidAndClockwise(mesh);
        Assert.Equal(3.0, CalculateMeshArea(mesh), precision: 6);
    }

    [Fact]
    public void Build_OuterContourWithOneHole_TriangulatesOnlyWalkableArea()
    {
        Vector3[] vertices =
        {
            // Outer: 4 x 4, area = 16.
            new(0f, 0f, 0f),
            new(4f, 0f, 0f),
            new(4f, 0f, 4f),
            new(0f, 0f, 4f),

            // Hole: 2 x 2, area = 4.
            new(1f, 0f, 1f),
            new(3f, 0f, 1f),
            new(3f, 0f, 3f),
            new(1f, 0f, 3f)
        };

        using ContoursMap source = CreateMap(
            regions: new[] { (RegionId: 0, FirstContour: 0, ContourCount: 2) },
            contours: new[]
            {
                (FirstVertex: 0, VertexCount: 4, Type: TracedContourType.Outer),
                (FirstVertex: 4, VertexCount: 4, Type: TracedContourType.Hole)
            },
            vertices: vertices);

        using NavMeshMap mesh = NavMeshTriangulator.Build(source);

        Assert.Equal(8, mesh.TriangleCount);
        AssertTrianglesValidAndClockwise(mesh);
        Assert.Equal(12.0, CalculateMeshArea(mesh), precision: 6);
        AssertTriangleCentroidsOutsideHole(mesh, minX: 1f, maxX: 3f, minZ: 1f, maxZ: 3f);
    }

    [Fact]
    public void Build_TwoDisjointOuterContoursInOneRegion_TriangulatesBothComponents()
    {
        Vector3[] vertices =
        {
            new(0f, 0f, 0f), new(1f, 0f, 0f), new(1f, 0f, 1f), new(0f, 0f, 1f),
            new(3f, 0f, 0f), new(4f, 0f, 0f), new(4f, 0f, 1f), new(3f, 0f, 1f)
        };

        using ContoursMap source = CreateMap(
            regions: new[] { (RegionId: 8, FirstContour: 0, ContourCount: 2) },
            contours: new[]
            {
                (FirstVertex: 0, VertexCount: 4, Type: TracedContourType.Outer),
                (FirstVertex: 4, VertexCount: 4, Type: TracedContourType.Outer)
            },
            vertices: vertices);

        using NavMeshMap mesh = NavMeshTriangulator.Build(source);

        Assert.Equal(4, mesh.TriangleCount);
        Assert.Equal(1, mesh.RegionCount);
        Assert.Equal(8, mesh.Regions[0].RegionId);
        Assert.Equal(0, mesh.Regions[0].FirstTriangle);
        Assert.Equal(4, mesh.Regions[0].TriangleCount);
        AssertTrianglesValidAndClockwise(mesh);
        Assert.Equal(2.0, CalculateMeshArea(mesh), precision: 6);
    }

    [Fact]
    public void Build_TwoRegions_CreatesIndependentTriangleRanges()
    {
        Vector3[] vertices =
        {
            new(0f, 0f, 0f), new(1f, 0f, 0f), new(1f, 0f, 1f), new(0f, 0f, 1f),
            new(2f, 0f, 0f), new(3f, 0f, 0f), new(3f, 0f, 1f), new(2f, 0f, 1f)
        };

        using ContoursMap source = CreateMap(
            regions: new[]
            {
                (RegionId: 10, FirstContour: 0, ContourCount: 1),
                (RegionId: 20, FirstContour: 1, ContourCount: 1)
            },
            contours: new[]
            {
                (FirstVertex: 0, VertexCount: 4, Type: TracedContourType.Outer),
                (FirstVertex: 4, VertexCount: 4, Type: TracedContourType.Outer)
            },
            vertices: vertices);

        using NavMeshMap mesh = NavMeshTriangulator.Build(source);

        Assert.Equal(4, mesh.TriangleCount);
        Assert.Equal(2, mesh.RegionCount);

        Assert.Equal(10, mesh.Regions[0].RegionId);
        Assert.Equal(0, mesh.Regions[0].FirstTriangle);
        Assert.Equal(2, mesh.Regions[0].TriangleCount);

        Assert.Equal(20, mesh.Regions[1].RegionId);
        Assert.Equal(2, mesh.Regions[1].FirstTriangle);
        Assert.Equal(2, mesh.Regions[1].TriangleCount);

        AssertTrianglesValidAndClockwise(mesh);
        Assert.Equal(2.0, CalculateMeshArea(mesh), precision: 6);
    }

    [Fact]
    public void Build_SharedBoundaryBetweenTwoRegions_MapsToTriangleEdges()
    {
        Vector3[] vertices =
        {
            // Region 0. Face 1 is the right edge: vertex 1 -> vertex 2.
            new(0f, 0f, 0f), new(1f, 0f, 0f), new(1f, 0f, 1f), new(0f, 0f, 1f),

            // Region 1. Face 7 is the left edge: vertex 7 -> vertex 4.
            new(1f, 0f, 0f), new(2f, 0f, 0f), new(2f, 0f, 1f), new(1f, 0f, 1f)
        };

        using ContoursMap source = CreateMap(
            regions: new[]
            {
                (RegionId: 0, FirstContour: 0, ContourCount: 1),
                (RegionId: 1, FirstContour: 1, ContourCount: 1)
            },
            contours: new[]
            {
                (FirstVertex: 0, VertexCount: 4, Type: TracedContourType.Outer),
                (FirstVertex: 4, VertexCount: 4, Type: TracedContourType.Outer)
            },
            vertices: vertices,
            connections: new[] { (FaceA: 1, FaceB: 7) });

        using NavMeshMap mesh = NavMeshTriangulator.Build(source);

        Assert.Equal(4, mesh.TriangleCount);
        Assert.Equal(1, mesh.ConnectionCount);

        var connection = mesh.Connections[0];
        Assert.InRange(connection.TriangleA, 0, mesh.TriangleCount - 1);
        Assert.InRange(connection.TriangleB, 0, mesh.TriangleCount - 1);
        Assert.NotEqual(connection.TriangleA, connection.TriangleB);
        Assert.InRange((int)connection.EdgeA, 0, 2);
        Assert.InRange((int)connection.EdgeB, 0, 2);

        AssertTriangleEdgeMatches(mesh, connection.TriangleA, connection.EdgeA, 1, 2);
        AssertTriangleEdgeMatches(mesh, connection.TriangleB, connection.EdgeB, 7, 4);
    }

    [Fact]
    public void Build_RegionWithoutContours_ReturnsEmptyRegionRange()
    {
        using ContoursMap source = CreateMap(
            regions: new[] { (RegionId: 42, FirstContour: 0, ContourCount: 0) },
            contours: Array.Empty<(int FirstVertex, int VertexCount, TracedContourType Type)>(),
            vertices: Array.Empty<Vector3>());

        using NavMeshMap mesh = NavMeshTriangulator.Build(source);

        Assert.Equal(1, mesh.RegionCount);
        Assert.Equal(0, mesh.TriangleCount);
        Assert.Equal(0, mesh.ConnectionCount);
        Assert.Equal(42, mesh.Regions[0].RegionId);
        Assert.Equal(0, mesh.Regions[0].TriangleCount);
    }

    [Fact]
    public void Build_HoleWithoutOuterContour_Throws()
    {
        using ContoursMap source = CreateMap(
            regions: new[] { (RegionId: 0, FirstContour: 0, ContourCount: 1) },
            contours: new[] { (FirstVertex: 0, VertexCount: 4, Type: TracedContourType.Hole) },
            vertices: Square(0f, 0f, 1f, 1f));

        Assert.Throws<InvalidOperationException>(
            () => NavMeshTriangulator.Build(source));
    }

    [Fact]
    public void Build_HoleOutsideAllOuterContours_Throws()
    {
        Vector3[] vertices =
        {
            new(0f, 0f, 0f), new(2f, 0f, 0f), new(2f, 0f, 2f), new(0f, 0f, 2f),
            new(3f, 0f, 3f), new(4f, 0f, 3f), new(4f, 0f, 4f), new(3f, 0f, 4f)
        };

        using ContoursMap source = CreateMap(
            regions: new[] { (RegionId: 0, FirstContour: 0, ContourCount: 2) },
            contours: new[]
            {
                (FirstVertex: 0, VertexCount: 4, Type: TracedContourType.Outer),
                (FirstVertex: 4, VertexCount: 4, Type: TracedContourType.Hole)
            },
            vertices: vertices);

        Assert.Throws<InvalidOperationException>(
            () => NavMeshTriangulator.Build(source));
    }

    [Fact]
    public void Build_ZeroAreaContour_Throws()
    {
        Vector3[] vertices =
        {
            new(0f, 0f, 0f),
            new(1f, 0f, 0f),
            new(2f, 0f, 0f)
        };

        using ContoursMap source = CreateMap(
            regions: new[] { (RegionId: 0, FirstContour: 0, ContourCount: 1) },
            contours: new[] { (FirstVertex: 0, VertexCount: 3, Type: TracedContourType.Outer) },
            vertices: vertices);

        Assert.Throws<InvalidOperationException>(
            () => NavMeshTriangulator.Build(source));
    }

    [Fact]
    public void Build_ConnectionReferencingInvalidFace_Throws()
    {
        using ContoursMap source = CreateMap(
            regions: new[] { (RegionId: 0, FirstContour: 0, ContourCount: 1) },
            contours: new[] { (FirstVertex: 0, VertexCount: 4, Type: TracedContourType.Outer) },
            vertices: Square(0f, 0f, 1f, 1f),
            connections: new[] { (FaceA: 100, FaceB: 1) });

        Assert.Throws<InvalidOperationException>(
            () => NavMeshTriangulator.Build(source));
    }

    [Fact]
    public void Build_InvalidRegionContourRange_Throws()
    {
        using ContoursMap source = CreateMap(
            regions: new[] { (RegionId: 0, FirstContour: 1, ContourCount: 1) },
            contours: new[] { (FirstVertex: 0, VertexCount: 4, Type: TracedContourType.Outer) },
            vertices: Square(0f, 0f, 1f, 1f));

        Assert.Throws<InvalidOperationException>(
            () => NavMeshTriangulator.Build(source));
    }

    [Fact]
    public void Build_NullSource_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(
            () => NavMeshTriangulator.Build(null));
    }

    private static Vector3[] Square(
        float minX,
        float minZ,
        float maxX,
        float maxZ)
    {
        return new[]
        {
            new Vector3(minX, 0f, minZ),
            new Vector3(maxX, 0f, minZ),
            new Vector3(maxX, 0f, maxZ),
            new Vector3(minX, 0f, maxZ)
        };
    }

    private static ContoursMap CreateMap(
        (int RegionId, int FirstContour, int ContourCount)[] regions,
        (int FirstVertex, int VertexCount, TracedContourType Type)[] contours,
        Vector3[] vertices,
        (int FaceA, int FaceB)[] connections = null)
    {
        connections ??= Array.Empty<(int FaceA, int FaceB)>();

        ContourBoundaryRegionRange[] regionData = new ContourBoundaryRegionRange[regions.Length];
        for (int i = 0; i < regions.Length; i++)
        {
            regionData[i] = new ContourBoundaryRegionRange
            {
                RegionId = regions[i].RegionId,
                FirstContour = regions[i].FirstContour,
                ContourCount = regions[i].ContourCount
            };
        }

        ContourBoundaryContourRange[] contourData = new ContourBoundaryContourRange[contours.Length];
        for (int i = 0; i < contours.Length; i++)
        {
            contourData[i] = new ContourBoundaryContourRange
            {
                FirstVertex = contours[i].FirstVertex,
                VertexCount = contours[i].VertexCount,
                Type = contours[i].Type
            };
        }

        TracedContourVertex[] vertexData = new TracedContourVertex[vertices.Length];
        for (int i = 0; i < vertices.Length; i++)
        {
            vertexData[i] = new TracedContourVertex
            {
                Position = vertices[i],
                GridX = (int)MathF.Round(vertices[i].X),
                GridZ = (int)MathF.Round(vertices[i].Z)
            };
        }

        ContourBoundaryConnection[] connectionData = new ContourBoundaryConnection[connections.Length];
        for (int i = 0; i < connections.Length; i++)
        {
            connectionData[i] = new ContourBoundaryConnection
            {
                FaceA = connections[i].FaceA,
                FaceB = connections[i].FaceB
            };
        }

        return new ContoursMap
        {
            Regions = RentCopy(regionData),
            Contours = RentCopy(contourData),
            Vertices = RentCopy(vertexData),
            Connections = RentCopy(connectionData),
            RegionCount = regionData.Length,
            ContourCount = contourData.Length,
            VertexCount = vertexData.Length,
            ConnectionCount = connectionData.Length
        };
    }

    private static T[] RentCopy<T>(T[] source)
    {
        if (source.Length == 0)
            return Array.Empty<T>();

        T[] result = ArrayPool<T>.Shared.Rent(source.Length);
        Array.Copy(source, result, source.Length);
        return result;
    }

    private static void AssertTrianglesValidAndClockwise(NavMeshMap mesh)
    {
        for (int i = 0; i < mesh.TriangleCount; i++)
        {
            NavMeshTriangle triangle = mesh.Triangles[i];

            Assert.InRange(triangle.A, 0, mesh.VertexCount - 1);
            Assert.InRange(triangle.B, 0, mesh.VertexCount - 1);
            Assert.InRange(triangle.C, 0, mesh.VertexCount - 1);

            Vector3 a = mesh.Vertices[triangle.A].Position;
            Vector3 b = mesh.Vertices[triangle.B].Position;
            Vector3 c = mesh.Vertices[triangle.C].Position;

            double cross = CrossXZ(a, b, c);
            Assert.True(cross < -1e-7, $"Triangle {i} has non-clockwise or degenerate winding: {cross}.");
        }
    }

    private static double CalculateMeshArea(NavMeshMap mesh)
    {
        double area = 0.0;

        for (int i = 0; i < mesh.TriangleCount; i++)
        {
            NavMeshTriangle triangle = mesh.Triangles[i];

            Vector3 a = mesh.Vertices[triangle.A].Position;
            Vector3 b = mesh.Vertices[triangle.B].Position;
            Vector3 c = mesh.Vertices[triangle.C].Position;

            area += Math.Abs(CrossXZ(a, b, c)) * 0.5;
        }

        return area;
    }

    private static void AssertTriangleCentroidsOutsideHole(
        NavMeshMap mesh,
        float minX,
        float maxX,
        float minZ,
        float maxZ)
    {
        for (int i = 0; i < mesh.TriangleCount; i++)
        {
            NavMeshTriangle triangle = mesh.Triangles[i];
            Vector3 a = mesh.Vertices[triangle.A].Position;
            Vector3 b = mesh.Vertices[triangle.B].Position;
            Vector3 c = mesh.Vertices[triangle.C].Position;

            float centerX = (a.X + b.X + c.X) / 3f;
            float centerZ = (a.Z + b.Z + c.Z) / 3f;

            bool insideHole =
                centerX > minX && centerX < maxX &&
                centerZ > minZ && centerZ < maxZ;

            Assert.False(insideHole, $"Triangle {i} has its centroid inside the hole.");
        }
    }

    private static void AssertTriangleEdgeMatches(
        NavMeshMap mesh,
        int triangleIndex,
        int edgeIndex,
        int expectedVertexA,
        int expectedVertexB)
    {
        NavMeshTriangle triangle = mesh.Triangles[triangleIndex];

        (int a, int b) = edgeIndex switch
        {
            0 => (triangle.A, triangle.B),
            1 => (triangle.B, triangle.C),
            2 => (triangle.C, triangle.A),
            _ => throw new ArgumentOutOfRangeException(nameof(edgeIndex))
        };

        bool matches =
            (a == expectedVertexA && b == expectedVertexB) ||
            (a == expectedVertexB && b == expectedVertexA);

        Assert.True(
            matches,
            $"Triangle edge ({a}, {b}) does not match expected edge " +
            $"({expectedVertexA}, {expectedVertexB}).");
    }

    private static double CrossXZ(Vector3 a, Vector3 b, Vector3 c)
    {
        return ((double)b.X - a.X) * ((double)c.Z - a.Z) -
               ((double)b.Z - a.Z) * ((double)c.X - a.X);
    }
}
