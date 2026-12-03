using System;
using System.Buffers;
using System.Collections.Generic;
using System.Numerics;
using Xunit;
using GameServer.Navigation.Builder.CompactHeightfieldGeneration;
using GameServer.Navigation.Builder.CountourGeneration;
using GameServer.Navigation.Builder.CountourGeneration.Approximation;
using GameServer.Navigation.Builder.CountourGeneration.Tracer;
using GameServer.Navigation.Builder.Connectivity.models;
using GameServer.Navigation.Builder.Regions.Models;
using GameServer.Navigation.Builder.CountourGeneration.Tracer.Models;
using GameServer.Navigation.Builder.CountourGeneration.Tracer.Meta;
using GameServer.Navigation.Builder.Connectivity.Meta;
using GameServer.Navigation.Builder.CountourGeneration.Models.Meta;
using GameServer.Navigation.Builder.CompactHeightfieldGeneration.Models;

namespace GameServer.Tests.Navigation.CountourGeneration.Approximation;

/// <summary>
/// Изолированные тесты BoundaryExtractor.
/// ConnectedHeightfield, RegionSet и TracedContoursMap подготавливаются вручную:
/// предыдущие этапы генерации в этих тестах не запускаются.
/// </summary>
public sealed class BoundaryExtractorTests
{
    [Fact]
    public void Build_SingleCell_CreatesOneClosedBoundaryContour()
    {
        ConnectedHeightfield field = CreateField(
            width: 1,
            depth: 1,
            spansPerColumn: new[] { 1 });
        RegionSet regions = CreateRegions(1, 0);

        using TracedContoursMap traced = CreateTracedMap(
            new[] { Square(0, 0, y: 0f, spanIndex: 0) });

        using var result = BoundaryExtractor.Build(field, regions, traced);

        Assert.Equal(1, result.RegionCount);
        Assert.Equal(1, result.ContourCount);
        Assert.Equal(4, result.VertexCount);
        Assert.Equal(0, result.ConnectionCount);

        Assert.Equal(0, result.Regions[0].RegionId);
        Assert.Equal(0, result.Regions[0].FirstContour);
        Assert.Equal(1, result.Regions[0].ContourCount);

        var contour = result.Contours[0];
        Assert.Equal(4, contour.VertexCount);
        Assert.Equal(TracedContourType.Outer, contour.Type);

        AssertContourGridCoordinates(
            result,
            contour,
            (0, 0), (1, 0), (1, 1), (0, 1));
    }

    [Fact]
    public void Build_EmptyRegions_ReturnsEmptyBoundaryMap()
    {
        ConnectedHeightfield field = CreateField(
            width: 0,
            depth: 0,
            spansPerColumn: Array.Empty<int>());
        RegionSet regions = CreateRegions(2);

        using TracedContoursMap traced = CreateTracedMap(
            Array.Empty<ContourSpec>(),
            Array.Empty<ContourSpec>());

        using var result = BoundaryExtractor.Build(field, regions, traced);

        Assert.Equal(2, result.RegionCount);
        Assert.Equal(0, result.ContourCount);
        Assert.Equal(0, result.VertexCount);
        Assert.Equal(0, result.ConnectionCount);

        Assert.Equal(0, result.Regions[0].RegionId);
        Assert.Equal(0, result.Regions[0].ContourCount);
        Assert.Equal(1, result.Regions[1].RegionId);
        Assert.Equal(0, result.Regions[1].ContourCount);
    }

    [Fact]
    public void Build_MultipleContoursInRegion_PreservesContourTypesAndRanges()
    {
        ConnectedHeightfield field = CreateField(
            width: 2,
            depth: 1,
            spansPerColumn: new[] { 1, 1 });
        RegionSet regions = CreateRegions(1, 0, 0);

        using TracedContoursMap traced = CreateTracedMap(
            new[]
            {
                Square(0, 0, y: 0f, spanIndex: 0),
                SquareClockwise(3, 0, y: 0f, spanIndex: 1)
            });

        using var result = BoundaryExtractor.Build(field, regions, traced);

        Assert.Equal(1, result.RegionCount);
        Assert.Equal(2, result.ContourCount);
        Assert.Equal(8, result.VertexCount);
        Assert.Equal(2, result.Regions[0].ContourCount);

        Assert.Equal(TracedContourType.Outer, result.Contours[0].Type);
        Assert.Equal(TracedContourType.Hole, result.Contours[1].Type);
        Assert.Equal(0, result.Contours[0].FirstVertex);
        Assert.Equal(4, result.Contours[0].VertexCount);
        Assert.Equal(4, result.Contours[1].FirstVertex);
        Assert.Equal(4, result.Contours[1].VertexCount);
    }

    [Fact]
    public void Build_AdjacentRegions_CreatesOneFaceConnectionWithOppositeOrientation()
    {
        // В BoundaryExtractor направление связи проверяется относительно стороны
        // границы: XPlus -> West, XMinus -> East.
        ConnectedHeightfield field = CreateField(
            width: 2,
            depth: 1,
            spansPerColumn: new[] { 1, 1 },
            connectionOffsets: new[] { 0, 1, 2 },
            connections: new[]
            {
                Link(targetSpanIndex: 1, NavigationDirection.West),
                Link(targetSpanIndex: 0, NavigationDirection.East)
            });
        RegionSet regions = CreateRegions(2, 0, 1);

        using TracedContoursMap traced = CreateTracedMap(
            new[] { Square(0, 0, y: 0f, spanIndex: 0) },
            new[] { Square(1, 0, y: 0f, spanIndex: 1) });

        using var result = BoundaryExtractor.Build(field, regions, traced);

        Assert.Equal(2, result.ContourCount);
        Assert.Equal(1, result.ConnectionCount);

        var connection = result.Connections[0];
        Assert.NotEqual(connection.FaceA, connection.FaceB);

        (Vector3 Start, Vector3 End) faceA = GetFace(result, connection.FaceA);
        (Vector3 Start, Vector3 End) faceB = GetFace(result, connection.FaceB);

        AssertVectorEqual(faceA.Start, faceB.End);
        AssertVectorEqual(faceA.End, faceB.Start);
        Assert.Equal(new Vector3(1f, 0f, 0f), faceA.Start);
        Assert.Equal(new Vector3(1f, 0f, 1f), faceA.End);
    }

    [Fact]
    public void Build_LongSharedBoundary_SimplifiesBothSidesToOneMatchingFacePair()
    {
        // Два прямоугольника 1x2. Их общая сторона состоит из двух исходных
        // рёбер, но после RDP должна стать одной общей гранью.
        ConnectedHeightfield field = CreateField(
            width: 2,
            depth: 2,
            spansPerColumn: new[] { 1, 1, 1, 1 },
            connectionOffsets: new[] { 0, 1, 2, 3, 4 },
            connections: new[]
            {
                Link(2, NavigationDirection.West),
                Link(3, NavigationDirection.West),
                Link(0, NavigationDirection.East),
                Link(1, NavigationDirection.East)
            });
        RegionSet regions = CreateRegions(2, 0, 0, 1, 1);

        using TracedContoursMap traced = CreateTracedMap(
            new[] { LeftTwoCellRectangle() },
            new[] { RightTwoCellRectangle() });

        using var result = BoundaryExtractor.Build(field, regions, traced);

        Assert.Equal(1, result.ConnectionCount);

        var connection = result.Connections[0];
        (Vector3 Start, Vector3 End) faceA = GetFace(result, connection.FaceA);
        (Vector3 Start, Vector3 End) faceB = GetFace(result, connection.FaceB);

        AssertVectorEqual(faceA.Start, faceB.End);
        AssertVectorEqual(faceA.End, faceB.Start);
        Assert.Equal(1f, faceA.Start.X, 4);
        Assert.Equal(1f, faceA.End.X, 4);
        Assert.Equal(2f, MathF.Abs(faceA.End.Z - faceA.Start.Z), 4);
    }

    [Fact]
    public void Build_AdjacentButUnconnectedSpans_DoesNotCreateFaceConnection()
    {
        ConnectedHeightfield field = CreateField(
            width: 2,
            depth: 1,
            spansPerColumn: new[] { 1, 1 });
        RegionSet regions = CreateRegions(2, 0, 1);

        using TracedContoursMap traced = CreateTracedMap(
            new[] { Square(0, 0, y: 0f, spanIndex: 0) },
            new[] { Square(1, 0, y: 0f, spanIndex: 1) });

        using var result = BoundaryExtractor.Build(field, regions, traced);

        Assert.Equal(2, result.ContourCount);
        Assert.Equal(0, result.ConnectionCount);
    }

    [Fact]
    public void Build_MultipleFloors_ConnectsOnlyPhysicallyLinkedFloor()
    {
        // В правой колонке два этажа. Только нижний физически связан
        // с нижним этажом левой колонки.
        ConnectedHeightfield field = CreateField(
            width: 2,
            depth: 1,
            spansPerColumn: new[] { 1, 2 },
            floorHeights: new ushort[] { 0, 0, 50 },
            connectionOffsets: new[] { 0, 1, 2, 2 },
            connections: new[]
            {
                Link(1, NavigationDirection.West),
                Link(0, NavigationDirection.East)
            });
        RegionSet regions = CreateRegions(3, 0, 1, 2);

        using TracedContoursMap traced = CreateTracedMap(
            new[] { Square(0, 0, y: 0f, spanIndex: 0) },
            new[] { Square(1, 0, y: 0f, spanIndex: 1) },
            new[] { Square(1, 0, y: 5f, spanIndex: 2) });

        using var result = BoundaryExtractor.Build(field, regions, traced);

        Assert.Equal(3, result.ContourCount);
        Assert.Equal(1, result.ConnectionCount);

        var connection = result.Connections[0];
        (Vector3 Start, Vector3 End) faceA = GetFace(result, connection.FaceA);
        (Vector3 Start, Vector3 End) faceB = GetFace(result, connection.FaceB);

        AssertVectorEqual(faceA.Start, faceB.End);
        AssertVectorEqual(faceA.End, faceB.Start);
        Assert.Equal(0f, faceA.Start.Y, 4);
        Assert.Equal(0f, faceA.End.Y, 4);
    }

    [Fact]
    public void Build_SlopedContour_PreservesWorldSpaceVertexPositions()
    {
        ConnectedHeightfield field = CreateField(
            width: 1,
            depth: 1,
            spansPerColumn: new[] { 1 });
        RegionSet regions = CreateRegions(1, 0);

        ContourSpec sloped = CreateContour(
            TracedContourType.Outer,
            Edge(new Vector3(0f, 0f, 0f), 0, ContourSide.ZMinus),
            Edge(new Vector3(1f, 1f, 0f), 0, ContourSide.XPlus),
            Edge(new Vector3(1f, 1f, 1f), 0, ContourSide.ZPlus),
            Edge(new Vector3(0f, 0f, 1f), 0, ContourSide.XMinus));

        using TracedContoursMap traced = CreateTracedMap(new[] { sloped });
        using var result = BoundaryExtractor.Build(field, regions, traced);

        Assert.Equal(4, result.VertexCount);

        Assert.Contains(result.Vertices.AsSpan(0, result.VertexCount).ToArray(),
            vertex => vertex.Position == new Vector3(0f, 0f, 0f));
        Assert.Contains(result.Vertices.AsSpan(0, result.VertexCount).ToArray(),
            vertex => vertex.Position == new Vector3(1f, 1f, 0f));
        Assert.Contains(result.Vertices.AsSpan(0, result.VertexCount).ToArray(),
            vertex => vertex.Position == new Vector3(1f, 1f, 1f));
        Assert.Contains(result.Vertices.AsSpan(0, result.VertexCount).ToArray(),
            vertex => vertex.Position == new Vector3(0f, 0f, 1f));
    }

    [Fact]
    public void Build_AdjacentEdgesWithDifferentNeighborRegions_SplitsSharedSegmentsIndependently()
    {
        // У центрального региона правая грань граничит с регионом 1,
        // а верхняя — с регионом 2. Эти два ребра соседние, но не должны
        // объединяться в один общий BoundarySegmentPlan.
        ConnectedHeightfield field = CreateField(
            width: 2,
            depth: 2,
            spansPerColumn: new[] { 1, 1, 1, 0 },
            connectionOffsets: new[] { 0, 2, 3, 4 },
            connections: new[]
            {
                Link(2, NavigationDirection.West), // span 0 -> east neighbor
                Link(1, NavigationDirection.North), // span 0 -> north neighbor
                Link(0, NavigationDirection.South), // north neighbor -> span 0
                Link(0, NavigationDirection.East) // east neighbor -> span 0
            });
        // Порядок Span соответствует колонкам x * Depth + z:
        // 0 = центральная, 1 = северная, 2 = восточная.
        RegionSet regions = CreateRegions(3, 0, 2, 1);

        using TracedContoursMap traced = CreateTracedMap(
            new[] { Square(0, 0, y: 0f, spanIndex: 0) },
            new[] { Square(1, 0, y: 0f, spanIndex: 2) },
            new[] { Square(0, 1, y: 0f, spanIndex: 1) });

        using var result = BoundaryExtractor.Build(field, regions, traced);

        Assert.Equal(3, result.ContourCount);
        Assert.Equal(2, result.ConnectionCount);

        AssertFaceConnectionMatchesGeometry(result, result.Connections[0]);
        AssertFaceConnectionMatchesGeometry(result, result.Connections[1]);
    }

    private static ConnectedHeightfield CreateField(
        int width,
        int depth,
        int[] spansPerColumn,
        ushort[] floorHeights = null,
        int[] connectionOffsets = null,
        CompactHeightfieldConnection[] connections = null)
    {
        if (spansPerColumn.Length != width * depth)
            throw new ArgumentException("spansPerColumn must match Width * Depth.", nameof(spansPerColumn));

        int spanCount = 0;
        var columns = new CompactHeightfieldColumn[spansPerColumn.Length];

        for (int i = 0; i < spansPerColumn.Length; i++)
        {
            columns[i] = new CompactHeightfieldColumn
            {
                FirstSpan = spanCount,
                SpanCount = spansPerColumn[i]
            };

            spanCount += spansPerColumn[i];
        }

        floorHeights ??= new ushort[spanCount];
        if (floorHeights.Length != spanCount)
            throw new ArgumentException("floorHeights must match the total span count.", nameof(floorHeights));

        var spans = new ConnectedHeightfieldSpan[spanCount];
        for (int i = 0; i < spans.Length; i++)
        {
            spans[i] = new ConnectedHeightfieldSpan
            {
                FloorHeight = floorHeights[i],
                SurfaceNormal = Vector3.UnitY
            };
        }

        connections ??= Array.Empty<CompactHeightfieldConnection>();
        connectionOffsets ??= new int[spanCount + 1];

        if (connectionOffsets.Length != spanCount + 1)
            throw new ArgumentException("connectionOffsets must contain SpanCount + 1 entries.", nameof(connectionOffsets));

        return new ConnectedHeightfield
        {
            Width = width,
            Depth = depth,
            CellSize = 1f,
            CellHeight = 1f,
            Origin = Vector3.Zero,
            Columns = columns,
            Spans = spans,
            SpanCount = spanCount,
            ConnectionOffsets = connectionOffsets,
            Connections = connections,
            ConnectionCount = connections.Length
        };
    }

    private static RegionSet CreateRegions(int regionCount, params int[] spanRegionIds)
    {
        return new RegionSet
        {
            RegionCount = regionCount,
            SpanRegionIds = spanRegionIds
        };
    }

    private static TracedContoursMap CreateTracedMap(params ContourSpec[][] contoursByRegion)
    {
        var regions = new TracedRegionRange[contoursByRegion.Length];
        var contours = new List<TracedContourRange>();
        var vertices = new List<TracedContourVertex>();
        var edges = new List<TracedContourEdge>();

        for (int regionIndex = 0; regionIndex < contoursByRegion.Length; regionIndex++)
        {
            int firstContour = contours.Count;

            foreach (ContourSpec contour in contoursByRegion[regionIndex])
            {
                int firstVertex = vertices.Count;

                foreach (EdgePoint edge in contour.Edges)
                {
                    vertices.Add(new TracedContourVertex
                    {
                        Position = edge.Position,
                        GridX = (int)MathF.Round(edge.Position.X),
                        GridZ = (int)MathF.Round(edge.Position.Z)
                    });

                    edges.Add(new TracedContourEdge
                    {
                        SourceSpanIndex = edge.SourceSpanIndex,
                        Side = edge.Side
                    });
                }

                contours.Add(new TracedContourRange
                {
                    FirstVertex = firstVertex,
                    VertexCount = contour.Edges.Length,
                    Type = contour.Type
                });
            }

            regions[regionIndex] = new TracedRegionRange
            {
                FirstContour = firstContour,
                ContourCount = contours.Count - firstContour
            };
        }

        TracedRegionRange[] pooledRegions = RentAndCopy(regions);
        TracedContourRange[] pooledContours = RentAndCopy(contours.ToArray());
        TracedContourVertex[] pooledVertices = RentAndCopy(vertices.ToArray());
        TracedContourEdge[] pooledEdges = RentAndCopy(edges.ToArray());

        return new TracedContoursMap
        {
            Regions = pooledRegions,
            Contours = pooledContours,
            Vertices = pooledVertices,
            Edges = pooledEdges,
            RegionCount = regions.Length,
            ContourCount = contours.Count,
            VertexCount = vertices.Count
        };
    }

    private static ContourSpec Square(int x, int z, float y, int spanIndex)
    {
        return CreateContour(
            TracedContourType.Outer,
            Edge(new Vector3(x, y, z), spanIndex, ContourSide.ZMinus),
            Edge(new Vector3(x + 1, y, z), spanIndex, ContourSide.XPlus),
            Edge(new Vector3(x + 1, y, z + 1), spanIndex, ContourSide.ZPlus),
            Edge(new Vector3(x, y, z + 1), spanIndex, ContourSide.XMinus));
    }

    private static ContourSpec SquareClockwise(int x, int z, float y, int spanIndex)
    {
        return CreateContour(
            TracedContourType.Hole,
            Edge(new Vector3(x, y, z), spanIndex, ContourSide.XMinus),
            Edge(new Vector3(x, y, z + 1), spanIndex, ContourSide.ZPlus),
            Edge(new Vector3(x + 1, y, z + 1), spanIndex, ContourSide.XPlus),
            Edge(new Vector3(x + 1, y, z), spanIndex, ContourSide.ZMinus));
    }

    private static ContourSpec LeftTwoCellRectangle()
    {
        return CreateContour(
            TracedContourType.Outer,
            Edge(new Vector3(0, 0, 0), 0, ContourSide.ZMinus),
            Edge(new Vector3(1, 0, 0), 0, ContourSide.XPlus),
            Edge(new Vector3(1, 0, 1), 1, ContourSide.XPlus),
            Edge(new Vector3(1, 0, 2), 1, ContourSide.ZPlus),
            Edge(new Vector3(0, 0, 2), 1, ContourSide.XMinus),
            Edge(new Vector3(0, 0, 1), 0, ContourSide.XMinus));
    }

    private static ContourSpec RightTwoCellRectangle()
    {
        return CreateContour(
            TracedContourType.Outer,
            Edge(new Vector3(1, 0, 0), 2, ContourSide.ZMinus),
            Edge(new Vector3(2, 0, 0), 2, ContourSide.XPlus),
            Edge(new Vector3(2, 0, 1), 3, ContourSide.XPlus),
            Edge(new Vector3(2, 0, 2), 3, ContourSide.ZPlus),
            Edge(new Vector3(1, 0, 2), 3, ContourSide.XMinus),
            Edge(new Vector3(1, 0, 1), 2, ContourSide.XMinus));
    }

    private static ContourSpec CreateContour(TracedContourType type, params EdgePoint[] edges)
    {
        return new ContourSpec(type, edges);
    }

    private static EdgePoint Edge(Vector3 position, int spanIndex, ContourSide side)
    {
        return new EdgePoint(position, spanIndex, side);
    }

    private static CompactHeightfieldConnection Link(
        int targetSpanIndex,
        NavigationDirection direction)
    {
        return new CompactHeightfieldConnection
        {
            TargetSpanIndex = targetSpanIndex,
            SharedClearance = 100,
            Direction = direction
        };
    }

    private static T[] RentAndCopy<T>(T[] source)
    {
        T[] result = ArrayPool<T>.Shared.Rent(Math.Max(1, source.Length));
        Array.Copy(source, 0, result, 0, source.Length);
        return result;
    }

    private static void AssertContourGridCoordinates(
        dynamic map,
        dynamic contour,
        params (int X, int Z)[] expected)
    {
        Assert.Equal(expected.Length, (int)contour.VertexCount);

        for (int i = 0; i < expected.Length; i++)
        {
            var vertex = map.Vertices[contour.FirstVertex + i];
            Assert.Equal(expected[i].X, (int)vertex.GridX);
            Assert.Equal(expected[i].Z, (int)vertex.GridZ);
        }
    }

    private static (Vector3 Start, Vector3 End) GetFace(dynamic map, int faceIndex)
    {
        for (int contourIndex = 0; contourIndex < (int)map.ContourCount; contourIndex++)
        {
            var contour = map.Contours[contourIndex];
            int first = contour.FirstVertex;
            int end = first + contour.VertexCount;

            if (faceIndex < first || faceIndex >= end)
                continue;

            int next = faceIndex + 1;
            if (next >= end)
                next = first;

            return (map.Vertices[faceIndex].Position, map.Vertices[next].Position);
        }

        throw new Xunit.Sdk.XunitException($"Face index {faceIndex} does not belong to an output contour.");
    }

    private static void AssertFaceConnectionMatchesGeometry(dynamic map, dynamic connection)
    {
        (Vector3 Start, Vector3 End) a = GetFace(map, connection.FaceA);
        (Vector3 Start, Vector3 End) b = GetFace(map, connection.FaceB);

        AssertVectorEqual(a.Start, b.End);
        AssertVectorEqual(a.End, b.Start);
    }

    private static void AssertVectorEqual(Vector3 expected, Vector3 actual)
    {
        Assert.True(
            Vector3.DistanceSquared(expected, actual) <= 0.0001f,
            $"Expected {expected}, actual {actual}.");
    }

    private sealed class ContourSpec
    {
        public TracedContourType Type { get; }
        public EdgePoint[] Edges { get; }

        public ContourSpec(TracedContourType type, EdgePoint[] edges)
        {
            Type = type;
            Edges = edges ?? throw new ArgumentNullException(nameof(edges));
        }
    }

    private readonly record struct EdgePoint(
        Vector3 Position,
        int SourceSpanIndex,
        ContourSide Side);
}
