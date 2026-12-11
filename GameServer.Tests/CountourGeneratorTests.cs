using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Merge.Models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Models.Meta;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Tracer;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Tracer.Meta;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Tracer.Models;
using GameServer.Navigation.Builder.Staps.CompactHeightfieldGeneration.Models;
using GameServer.Navigation.Builder.Staps.Connectivity.Meta;
using GameServer.Navigation.Builder.Staps.Connectivity.models;
using GameServer.Navigation.Builder.Staps.CountourGeneration;
using GameServer.Navigation.Builder.Staps.CountourGeneration.Models;
using GameServer.Navigation.Builder.Staps.Regions.Models;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Numerics;
using Xunit;

namespace GameServer.Tests.Navigation.CountourGeneration;

/// <summary>
/// Интеграционные тесты полного этапа генерации контуров:
/// RawMapBuilder -> ContourMerger -> ContourTracer -> BoundaryExtractor.
/// Входные ConnectedHeightfield и RegionSet собираются вручную,
/// чтобы тестировать именно генерацию контуров, не повторяя предыдущие этапы.
/// </summary>
public sealed class ContourTracerTests
{
    [Fact]
    public void Build_SingleCounterClockwiseLoop_CreatesOneOuterContour()
    {
        using MergedContoursMap merged = CreateMap(
            new[] { Square(0, 0, 2) });

        using TracedContoursMap result = ContourTracer.Build(merged);

        Assert.Equal(1, result.RegionCount);
        Assert.Equal(1, result.ContourCount);
        Assert.Equal(4, result.VertexCount);

        TracedRegionRange region = result.Regions[0];
        Assert.Equal(0, region.FirstContour);
        Assert.Equal(1, region.ContourCount);

        TracedContourRange contour = result.Contours[region.FirstContour];
        Assert.Equal(0, contour.FirstVertex);
        Assert.Equal(4, contour.VertexCount);
        Assert.Equal(TracedContourType.Outer, contour.Type);

        AssertContourVertices(
            result,
            contour,
            new GridPoint(0, 0),
            new GridPoint(2, 0),
            new GridPoint(2, 2),
            new GridPoint(0, 2));
    }

    [Fact]
    public void Build_ClockwiseLoop_ClassifiesContourAsHole()
    {
        GridPoint[] clockwise =
        {
            new(0, 0),
            new(0, 2),
            new(2, 2),
            new(2, 0)
        };

        using MergedContoursMap merged = CreateMap(new[] { clockwise });
        using TracedContoursMap result = ContourTracer.Build(merged);

        Assert.Equal(1, result.ContourCount);
        Assert.Equal(4, result.VertexCount);
        Assert.Equal(TracedContourType.Hole, result.Contours[0].Type);
    }

    [Fact]
    public void Build_TwoDisjointLoopsInSameRegion_CreatesTwoContours()
    {
        using MergedContoursMap merged = CreateMap(
            new[]
            {
                Square(0, 0, 2),
                Square(5, 0, 2)
            });

        using TracedContoursMap result = ContourTracer.Build(merged);

        Assert.Equal(2, result.ContourCount);
        Assert.Equal(8, result.VertexCount);
        Assert.Equal(2, result.Regions[0].ContourCount);

        TracedContourRange first = result.Contours[0];
        TracedContourRange second = result.Contours[1];

        Assert.Equal(0, first.FirstVertex);
        Assert.Equal(4, first.VertexCount);
        Assert.Equal(4, second.FirstVertex);
        Assert.Equal(4, second.VertexCount);
        Assert.Equal(TracedContourType.Outer, first.Type);
        Assert.Equal(TracedContourType.Outer, second.Type);

        AssertContourVertices(
            result,
            first,
            new GridPoint(0, 0),
            new GridPoint(2, 0),
            new GridPoint(2, 2),
            new GridPoint(0, 2));

        AssertContourVertices(
            result,
            second,
            new GridPoint(5, 0),
            new GridPoint(7, 0),
            new GridPoint(7, 2),
            new GridPoint(5, 2));
    }

    [Fact]
    public void Build_OuterAndInnerLoops_ClassifiesBothContourTypes()
    {
        GridPoint[] outer = Square(0, 0, 6);
        GridPoint[] innerClockwise =
        {
            new(2, 2),
            new(2, 4),
            new(4, 4),
            new(4, 2)
        };

        using MergedContoursMap merged = CreateMap(
            new[] { outer, innerClockwise });
        using TracedContoursMap result = ContourTracer.Build(merged);

        Assert.Equal(2, result.ContourCount);
        Assert.Equal(8, result.VertexCount);
        Assert.Equal(TracedContourType.Outer, result.Contours[0].Type);
        Assert.Equal(TracedContourType.Hole, result.Contours[1].Type);
        Assert.Equal(4, result.Contours[0].VertexCount);
        Assert.Equal(4, result.Contours[1].VertexCount);
    }

    [Fact]
    public void Build_MultipleRegions_WritesContourAndVertexRangesCorrectly()
    {
        // В регионе 0 два контура, регион 1 пустой, регион 2 один контур.
        using MergedContoursMap merged = CreateMap(
            new[] { Square(0, 0, 1), Square(3, 0, 1) },
            Array.Empty<GridPoint[]>(),
            new[] { Square(6, 0, 1) });

        using TracedContoursMap result = ContourTracer.Build(merged);

        Assert.Equal(3, result.RegionCount);
        Assert.Equal(3, result.ContourCount);
        Assert.Equal(12, result.VertexCount);

        Assert.Equal(0, result.Regions[0].FirstContour);
        Assert.Equal(2, result.Regions[0].ContourCount);

        Assert.Equal(2, result.Regions[1].FirstContour);
        Assert.Equal(0, result.Regions[1].ContourCount);

        Assert.Equal(2, result.Regions[2].FirstContour);
        Assert.Equal(1, result.Regions[2].ContourCount);

        Assert.Equal(0, result.Contours[0].FirstVertex);
        Assert.Equal(4, result.Contours[1].FirstVertex);
        Assert.Equal(8, result.Contours[2].FirstVertex);

        AssertContourVertices(
            result,
            result.Contours[2],
            new GridPoint(6, 0),
            new GridPoint(7, 0),
            new GridPoint(7, 1),
            new GridPoint(6, 1));
    }

    [Fact]
    public void Build_EmptyRegions_ReturnsEmptyContourMap()
    {
        using MergedContoursMap merged = CreateMap(
            Array.Empty<GridPoint[]>(),
            Array.Empty<GridPoint[]>());

        using TracedContoursMap result = ContourTracer.Build(merged);

        Assert.Equal(2, result.RegionCount);
        Assert.Equal(0, result.ContourCount);
        Assert.Equal(0, result.VertexCount);
        Assert.Equal(0, result.Regions[0].ContourCount);
        Assert.Equal(0, result.Regions[1].ContourCount);
    }

    [Fact]
    public void Build_PreservesEdgeMetadataInTracedOrder()
    {
        using MergedContoursMap merged = CreateMap(
            new[] { Square(0, 0, 2) });

        using TracedContoursMap result = ContourTracer.Build(merged);

        TracedContourRange contour = result.Contours[0];
        Assert.Equal(4, contour.VertexCount);

        for (int i = 0; i < contour.VertexCount; i++)
        {
            TracedContourEdge edge = result.Edges[contour.FirstVertex + i];
            Assert.Equal(100 + i, edge.SourceSpanIndex);
            Assert.Equal(GetSideForEdge(i), edge.Side);
        }
    }

    [Fact]
    public void Build_RejectsMultipleOutgoingConnectionsFromOneVertex()
    {
        GridPoint[] vertices = Square(0, 0, 2);
        (int Start, int End)[] edges =
        {
            (0, 1), (1, 2), (2, 3), (3, 0),
            (0, 2)
        };

        using MergedContoursMap merged = CreateSingleRegionMap(vertices, edges);

        InvalidOperationException exception =
            Assert.Throws<InvalidOperationException>(() => ContourTracer.Build(merged));

        Assert.Contains("multiple outgoing connections", exception.Message);
    }

    [Fact]
    public void Build_RejectsMultipleIncomingConnectionsToOneVertex()
    {
        GridPoint[] vertices =
        {
            new(0, 0), new(2, 0), new(2, 2), new(0, 2), new(5, 5)
        };
        (int Start, int End)[] edges =
        {
            (0, 1), (1, 2), (2, 3), (3, 0),
            (4, 0)
        };

        using MergedContoursMap merged = CreateSingleRegionMap(vertices, edges);

        InvalidOperationException exception =
            Assert.Throws<InvalidOperationException>(() => ContourTracer.Build(merged));

        Assert.Contains("multiple incoming connections", exception.Message);
    }

    [Fact]
    public void Build_RejectsVertexWithoutOutgoingConnection()
    {
        GridPoint[] vertices =
        {
            new(0, 0), new(2, 0), new(2, 2), new(0, 2), new(5, 5)
        };
        (int Start, int End)[] edges =
        {
            (0, 1), (1, 2), (2, 3), (3, 0)
        };

        using MergedContoursMap merged = CreateSingleRegionMap(vertices, edges);

        InvalidOperationException exception =
            Assert.Throws<InvalidOperationException>(() => ContourTracer.Build(merged));

        Assert.Contains("no outgoing connection", exception.Message);
    }

    [Fact]
    public void Build_RejectsContourWithFewerThanThreeEdges()
    {
        GridPoint[] vertices = { new(0, 0), new(1, 0) };
        (int Start, int End)[] edges = { (0, 1), (1, 0) };

        using MergedContoursMap merged = CreateSingleRegionMap(vertices, edges);

        InvalidOperationException exception =
            Assert.Throws<InvalidOperationException>(() => ContourTracer.Build(merged));

        Assert.Contains("at least three vertices", exception.Message);
    }

    [Fact]
    public void Build_RejectsContourWithZeroSignedArea()
    {
        GridPoint[] vertices =
        {
            new(0, 0),
            new(1, 0),
            new(2, 0)
        };
        (int Start, int End)[] edges = { (0, 1), (1, 2), (2, 0) };

        using MergedContoursMap merged = CreateSingleRegionMap(vertices, edges);

        InvalidOperationException exception =
            Assert.Throws<InvalidOperationException>(() => ContourTracer.Build(merged));

        Assert.Contains("zero signed area", exception.Message);
    }

    [Fact]
    public void Build_RejectsConnectionReferencingVertexOutsideItsRegion()
    {
        using MergedContoursMap merged = CreateMap(
            new[] { Square(0, 0, 2) },
            new[] { Square(5, 0, 2) });

        // Последнее ребро региона 0 теперь ссылается на вершину региона 1.
        RegionMergedRange firstRegion = merged.Regions[0];
        int lastConnectionIndex =
            firstRegion.FirstConnection + firstRegion.ConnectionCount - 1;

        ContourConnection connection = merged.Connections[lastConnectionIndex];
        connection.EndVertexIndex = merged.Regions[1].FirstVertex;
        merged.Connections[lastConnectionIndex] = connection;

        InvalidOperationException exception =
            Assert.Throws<InvalidOperationException>(() => ContourTracer.Build(merged));

        Assert.Contains("outside region 0", exception.Message);
    }

    private static MergedContoursMap CreateMap(params GridPoint[][][] contoursByRegion)
    {
        var regions = new RegionMergedRange[contoursByRegion.Length];
        var vertices = new System.Collections.Generic.List<ContourVertex>();
        var connections = new System.Collections.Generic.List<ContourConnection>();

        int sourceSpanIndex = 100;

        for (int regionIndex = 0; regionIndex < contoursByRegion.Length; regionIndex++)
        {
            GridPoint[][] regionContours = contoursByRegion[regionIndex];
            int firstVertex = vertices.Count;
            int firstConnection = connections.Count;

            foreach (GridPoint[] contour in regionContours)
            {
                if (contour == null || contour.Length < 2)
                    throw new ArgumentException("Each fixture contour must contain at least two vertices.");

                int contourFirstVertex = vertices.Count;

                foreach (GridPoint point in contour)
                {
                    vertices.Add(new ContourVertex
                    {
                        Position = new Vector3(point.X, regionIndex, point.Z),
                        GridX = point.X,
                        GridZ = point.Z
                    });
                }

                for (int i = 0; i < contour.Length; i++)
                {
                    int start = contourFirstVertex + i;
                    int end = contourFirstVertex + ((i + 1) % contour.Length);

                    connections.Add(new ContourConnection
                    {
                        StartVertexIndex = start,
                        EndVertexIndex = end,
                        SourceSpanIndex = sourceSpanIndex++,
                        Side = GetSideForEdge(i)
                    });
                }
            }

            regions[regionIndex] = new RegionMergedRange
            {
                FirstVertex = firstVertex,
                VertexCount = vertices.Count - firstVertex,
                FirstConnection = firstConnection,
                ConnectionCount = connections.Count - firstConnection
            };
        }

        RegionMergedRange[] pooledRegions = RentAndCopy(regions);
        ContourVertex[] pooledVertices = RentAndCopy(vertices.ToArray());
        ContourConnection[] pooledConnections = RentAndCopy(connections.ToArray());

        return new MergedContoursMap
        {
            Regions = pooledRegions,
            Vertices = pooledVertices,
            Connections = pooledConnections,
            RegionCount = regions.Length,
            VertexCount = vertices.Count,
            ConnectionCount = connections.Count
        };
    }

    private static MergedContoursMap CreateSingleRegionMap(
        GridPoint[] points,
        (int Start, int End)[] edges)
    {
        var vertices = new ContourVertex[points.Length];
        for (int i = 0; i < points.Length; i++)
        {
            vertices[i] = new ContourVertex
            {
                Position = new Vector3(points[i].X, 0, points[i].Z),
                GridX = points[i].X,
                GridZ = points[i].Z
            };
        }

        var connections = new ContourConnection[edges.Length];
        for (int i = 0; i < edges.Length; i++)
        {
            connections[i] = new ContourConnection
            {
                StartVertexIndex = edges[i].Start,
                EndVertexIndex = edges[i].End,
                SourceSpanIndex = 200 + i,
                Side = GetSideForEdge(i)
            };
        }

        RegionMergedRange[] regions =
        {
            new RegionMergedRange
            {
                FirstVertex = 0,
                VertexCount = vertices.Length,
                FirstConnection = 0,
                ConnectionCount = connections.Length
            }
        };

        return new MergedContoursMap
        {
            Regions = RentAndCopy(regions),
            Vertices = RentAndCopy(vertices),
            Connections = RentAndCopy(connections),
            RegionCount = 1,
            VertexCount = vertices.Length,
            ConnectionCount = connections.Length
        };
    }

    private static T[] RentAndCopy<T>(T[] source)
    {
        T[] rented = ArrayPool<T>.Shared.Rent(Math.Max(1, source.Length));
        Array.Copy(source, 0, rented, 0, source.Length);
        return rented;
    }

    private static GridPoint[] Square(int minX, int minZ, int size)
    {
        // Положительная знаковая площадь: обход против часовой стрелки
        // в координатах (X, Z), что в реализации соответствует Outer.
        return new[]
        {
            new GridPoint(minX, minZ),
            new GridPoint(minX + size, minZ),
            new GridPoint(minX + size, minZ + size),
            new GridPoint(minX, minZ + size)
        };
    }

    private static ContourSide GetSideForEdge(int index)
    {
        return (index % 4) switch
        {
            0 => ContourSide.ZMinus,
            1 => ContourSide.XPlus,
            2 => ContourSide.ZPlus,
            _ => ContourSide.XMinus
        };
    }

    private static void AssertContourVertices(
        TracedContoursMap map,
        TracedContourRange contour,
        params GridPoint[] expected)
    {
        Assert.Equal(expected.Length, contour.VertexCount);

        for (int i = 0; i < expected.Length; i++)
        {
            TracedContourVertex actual = map.Vertices[contour.FirstVertex + i];
            Assert.Equal(expected[i].X, actual.GridX);
            Assert.Equal(expected[i].Z, actual.GridZ);
            Assert.Equal(new Vector3(expected[i].X, actual.Position.Y, expected[i].Z), actual.Position);
        }
    }

    private readonly record struct GridPoint(int X, int Z);
}
