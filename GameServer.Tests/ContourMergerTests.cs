using System;
using System.Collections.Generic;
using System.Numerics;
using Xunit;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CompactHeightfieldGeneration.Models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Connectivity.Meta;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Connectivity.models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Merge;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Raw;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Regions.Models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Merge.Models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Raw.Models;

namespace GameServer.Tests.Navigation.CountourGeneration.Merge;

/// <summary>
/// Изолированные тесты ContourMerger.
/// RawContoursMap создаётся предыдущим этапом, после чего проверяется
/// только объединение вершин и перенумерация ContourConnection.
/// </summary>
public sealed class ContourMergerTests
{
    [Fact]
    public void Build_SingleCell_MergesFourCornersIntoFourVertices()
    {
        var (field, regions) = CreateGrid(
            occupied: new[,] { { true } },
            regionCount: 1,
            regionsByColumn: new[] { 0 });

        using MergedContoursMap result = BuildMerged(field, regions);

        Assert.Equal(1, result.RegionCount);
        Assert.Equal(4, result.VertexCount);
        Assert.Equal(4, result.ConnectionCount);

        RegionMergedRange range = result.Regions[0];
        Assert.Equal(4, range.VertexCount);
        Assert.Equal(4, range.ConnectionCount);

        AssertVertexCoordinates(
            result,
            range,
            (0, 0), (0, 1), (1, 0), (1, 1));

        AssertConnectionsAreValid(result, range, expectedSourceSpans: new[] { 0, 0, 0, 0 });
    }

    [Fact]
    public void Build_TwoAdjacentCellsInSameRegion_MergesSharedCorners()
    {
        var (field, regions) = CreateGrid(
            occupied: new[,] { { true, true } },
            regionCount: 1,
            regionsByColumn: new[] { 0, 0 });

        using MergedContoursMap result = BuildMerged(field, regions);

        RegionMergedRange range = result.Regions[0];

        // 6 граничных сегментов прямоугольника и 6 уникальных вершин.
        Assert.Equal(6, range.ConnectionCount);
        Assert.Equal(6, range.VertexCount);
        Assert.Equal(6, result.VertexCount);

        AssertVertexCoordinates(
            result,
            range,
            (0, 0), (0, 1),
            (1, 0), (1, 1),
            (2, 0), (2, 1));

        AssertConnectionsAreValid(result, range, expectedSourceSpans: new[] { 0, 0, 0, 1, 1, 1 });
    }

    [Fact]
    public void Build_TwoAdjacentRegions_DoesNotMergeVerticesAcrossRegions()
    {
        var (field, regions) = CreateGrid(
            occupied: new[,] { { true, true } },
            regionCount: 2,
            regionsByColumn: new[] { 0, 1 });

        using MergedContoursMap result = BuildMerged(field, regions);

        Assert.Equal(2, result.RegionCount);
        Assert.Equal(8, result.VertexCount);
        Assert.Equal(8, result.ConnectionCount);

        RegionMergedRange first = result.Regions[0];
        RegionMergedRange second = result.Regions[1];

        Assert.Equal(4, first.VertexCount);
        Assert.Equal(4, first.ConnectionCount);
        Assert.Equal(4, second.VertexCount);
        Assert.Equal(4, second.ConnectionCount);

        // Координаты общей границы совпадают, но индексы принадлежат
        // разным диапазонам и потому не должны быть объединены.
        int firstBoundaryVertices = CountVerticesAtX(result, first, 1);
        int secondBoundaryVertices = CountVerticesAtX(result, second, 1);
        Assert.Equal(2, firstBoundaryVertices);
        Assert.Equal(2, secondBoundaryVertices);

        Assert.True(first.FirstVertex + first.VertexCount <= second.FirstVertex);
    }

    [Fact]
    public void Build_TwoByTwoCellsInSameRegion_ProducesEightPerimeterVertices()
    {
        var (field, regions) = CreateGrid(
            occupied: new[,]
            {
                { true, true },
                { true, true }
            },
            regionCount: 1,
            regionsByColumn: new[] { 0, 0, 0, 0 });

        using MergedContoursMap result = BuildMerged(field, regions);

        RegionMergedRange range = result.Regions[0];
        Assert.Equal(8, range.ConnectionCount);
        Assert.Equal(8, range.VertexCount);
        Assert.Equal(8, result.VertexCount);

        // У четырёх ячеек остаются только 8 вершины внешнего периметра,
        // включая промежуточные точки на сторонах длиной 2.
        AssertVertexCoordinates(
            result,
            range,
            (0, 0), (0, 1), (0, 2),
            (1, 0), (1, 2),
            (2, 0), (2, 1), (2, 2));

        AssertConnectionsAreValid(result, range, expectedSourceSpans: null);
    }

    [Fact]
    public void Build_AdjacentSpansWithoutPhysicalConnection_DoesNotMergeTheirVertices()
    {
        var (field, regions) = CreateGrid(
            occupied: new[,] { { true, true } },
            regionCount: 1,
            regionsByColumn: new[] { 0, 0 },
            connectAdjacentCells: false);

        using MergedContoursMap result = BuildMerged(field, regions);

        RegionMergedRange range = result.Regions[0];

        // Обе ячейки имеют один RegionId, но без Connection это два
        // независимых набора углов. Совпадающие координаты x=1 не сливаются.
        Assert.Equal(8, range.ConnectionCount);
        Assert.Equal(8, range.VertexCount);
        Assert.Equal(8, result.VertexCount);
        Assert.Equal(6, GetUniqueGridCoordinates(result, range).Count);

        Assert.Equal(4, CountVerticesAtX(result, range, 1));
        Assert.Equal(2, CountVerticesAtCoordinate(result, range, 1, 0));
        Assert.Equal(2, CountVerticesAtCoordinate(result, range, 1, 1));
    }

    [Fact]
    public void Build_TwoFloorsInOneColumn_DoesNotMergeVerticesBetweenFloors()
    {
        ConnectedHeightfield field = CreateConnectedField(
            width: 1,
            depth: 1,
            columns: new[]
            {
                new CompactHeightfieldColumn { FirstSpan = 0, SpanCount = 2 }
            },
            spans: new[] { GroundSpan(10), GroundSpan(60) },
            connectionOffsets: new[] { 0, 0, 0 },
            connections: Array.Empty<CompactHeightfieldConnection>());

        RegionSet regions = CreateRegionSet(1, new[] { 1, 1 });

        using MergedContoursMap result = BuildMerged(field, regions);

        RegionMergedRange range = result.Regions[0];
        Assert.Equal(8, range.ConnectionCount);
        Assert.Equal(8, range.VertexCount);
        Assert.Equal(8, result.VertexCount);

        Assert.Equal(4, CountVerticesAtY(result, range, 1f));
        Assert.Equal(4, CountVerticesAtY(result, range, 6f));
    }

    [Fact]
    public void Build_NeighborColumnHasTwoFloors_MergesOnlyPhysicallyLinkedFloor()
    {
        ConnectedHeightfield field = CreateConnectedField(
            width: 2,
            depth: 1,
            columns: new[]
            {
                new CompactHeightfieldColumn { FirstSpan = 0, SpanCount = 1 },
                new CompactHeightfieldColumn { FirstSpan = 1, SpanCount = 2 }
            },
            spans: new[]
            {
                GroundSpan(10), // 0: слева, нижний этаж
                GroundSpan(10), // 1: справа, нижний этаж
                GroundSpan(60)  // 2: справа, верхний этаж
            },
            connectionOffsets: new[] { 0, 1, 2, 2 },
            connections: new[]
            {
                Link(1, NavigationDirection.East),
                Link(0, NavigationDirection.West)
            });

        RegionSet regions = CreateRegionSet(2, new[] { 1, 1, 2 });

        using MergedContoursMap result = BuildMerged(field, regions);

        Assert.Equal(2, result.RegionCount);
        Assert.Equal(10, result.VertexCount);
        Assert.Equal(10, result.ConnectionCount);

        RegionMergedRange lower = result.Regions[0];
        RegionMergedRange upper = result.Regions[1];

        // Два связанных нижних Span образуют прямоугольник: 6 вершин.
        Assert.Equal(6, lower.VertexCount);
        Assert.Equal(6, lower.ConnectionCount);
        Assert.Equal(6, CountVerticesAtY(result, lower, 1f));

        // Верхний Span не связан с нижним соседом: его 4 угла остаются отдельно.
        Assert.Equal(4, upper.VertexCount);
        Assert.Equal(4, upper.ConnectionCount);
        Assert.Equal(4, CountVerticesAtY(result, upper, 6f));

        AssertConnectionsAreValid(result, lower, expectedSourceSpans: null);
        AssertConnectionsAreValid(result, upper, expectedSourceSpans: new[] { 2, 2, 2, 2 });
    }

    [Fact]
    public void Build_TwoConnectedFloorPairsInSameRegion_MergesEachFloorIndependently()
    {
        ConnectedHeightfield field = CreateConnectedField(
            width: 2,
            depth: 1,
            columns: new[]
            {
                new CompactHeightfieldColumn { FirstSpan = 0, SpanCount = 2 },
                new CompactHeightfieldColumn { FirstSpan = 2, SpanCount = 2 }
            },
            spans: new[]
            {
                GroundSpan(10), // 0: слева, нижний
                GroundSpan(60), // 1: слева, верхний
                GroundSpan(10), // 2: справа, нижний
                GroundSpan(60)  // 3: справа, верхний
            },
            connectionOffsets: new[] { 0, 1, 2, 3, 4 },
            connections: new[]
            {
                Link(2, NavigationDirection.East),
                Link(3, NavigationDirection.East),
                Link(0, NavigationDirection.West),
                Link(1, NavigationDirection.West)
            });

        // Один RegionId намеренно используется для двух несвязанных
        // вертикальных компонентов. Они должны объединяться только внутри
        // своих этажей, но не друг с другом.
        RegionSet regions = CreateRegionSet(1, new[] { 1, 1, 1, 1 });

        using MergedContoursMap result = BuildMerged(field, regions);

        RegionMergedRange range = result.Regions[0];
        Assert.Equal(12, range.ConnectionCount);
        Assert.Equal(12, range.VertexCount);

        Assert.Equal(6, CountVerticesAtY(result, range, 1f));
        Assert.Equal(6, CountVerticesAtY(result, range, 6f));
    }

    [Fact]
    public void Build_EmptyRegions_ProducesZeroVerticesAndConnections()
    {
        var (field, regions) = CreateGrid(
            occupied: new[,] { { false, false } },
            regionCount: 2,
            regionsByColumn: new[] { -1, -1 });

        using MergedContoursMap result = BuildMerged(field, regions);

        Assert.Equal(2, result.RegionCount);
        Assert.Equal(0, result.VertexCount);
        Assert.Equal(0, result.ConnectionCount);

        Assert.Equal(0, result.Regions[0].VertexCount);
        Assert.Equal(0, result.Regions[0].ConnectionCount);
        Assert.Equal(0, result.Regions[1].VertexCount);
        Assert.Equal(0, result.Regions[1].ConnectionCount);
    }

    [Fact]
    public void Build_PreservesConnectionMetadataAndRemapsEveryEndpoint()
    {
        var (field, regions) = CreateGrid(
            occupied: new[,] { { true, true } },
            regionCount: 1,
            regionsByColumn: new[] { 0, 0 });

        using RawContoursMap raw = RawMapBuilder.BuildRawCountur(field, regions);
        using MergedContoursMap result = ContourMerger.Build(field, regions, raw);

        RegionRawRange rawRange = raw.Regions[0];
        RegionMergedRange mergedRange = result.Regions[0];

        Assert.Equal(rawRange.ConnectionCount, mergedRange.ConnectionCount);

        for (int i = 0; i < rawRange.ConnectionCount; i++)
        {
            RawContourConnection rawConnection =
                raw.Connections[rawRange.FirstConnection + i];

            ContourConnection mergedConnection =
                result.Connections[mergedRange.FirstConnection + i];

            Assert.Equal(rawConnection.SourceSpanIndex, mergedConnection.SourceSpanIndex);
            Assert.Equal(rawConnection.Side, mergedConnection.Side);

            Assert.InRange(
                mergedConnection.StartVertexIndex,
                mergedRange.FirstVertex,
                mergedRange.FirstVertex + mergedRange.VertexCount - 1);

            Assert.InRange(
                mergedConnection.EndVertexIndex,
                mergedRange.FirstVertex,
                mergedRange.FirstVertex + mergedRange.VertexCount - 1);

            Assert.NotEqual(
                mergedConnection.StartVertexIndex,
                mergedConnection.EndVertexIndex);

            RawContourVertex rawStart = raw.Vertices[rawConnection.StartVertexIndex];
            RawContourVertex rawEnd = raw.Vertices[rawConnection.EndVertexIndex];
            ContourVertex mergedStart = result.Vertices[mergedConnection.StartVertexIndex];
            ContourVertex mergedEnd = result.Vertices[mergedConnection.EndVertexIndex];

            Assert.Equal(rawStart.GridX, mergedStart.GridX);
            Assert.Equal(rawStart.GridZ, mergedStart.GridZ);
            Assert.Equal(rawEnd.GridX, mergedEnd.GridX);
            Assert.Equal(rawEnd.GridZ, mergedEnd.GridZ);
        }
    }

    private static MergedContoursMap BuildMerged(
        ConnectedHeightfield field,
        RegionSet regions)
    {
        using RawContoursMap raw = RawMapBuilder.BuildRawCountur(field, regions);
        return ContourMerger.Build(field, regions, raw);
    }

    private static (ConnectedHeightfield Field, RegionSet Regions) CreateGrid(
        bool[,] occupied,
        int regionCount,
        int[] regionsByColumn,
        bool connectAdjacentCells = true)
    {
        int depth = occupied.GetLength(0);
        int width = occupied.GetLength(1);
        int columnCount = width * depth;

        if (regionsByColumn == null || regionsByColumn.Length != columnCount)
            throw new ArgumentException("regionsByColumn must contain one entry per column.", nameof(regionsByColumn));

        var columns = new CompactHeightfieldColumn[columnCount];
        var cellToSpan = new int[columnCount];
        Array.Fill(cellToSpan, -1);

        var spans = new List<ConnectedHeightfieldSpan>();
        var spanRegionIds = new List<int>();

        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < depth; z++)
            {
                int columnIndex = z * width + x;
                int firstSpan = spans.Count;

                if (occupied[z, x])
                {
                    int regionIndex = regionsByColumn[columnIndex];

                    if (regionIndex < -1 || regionIndex >= regionCount)
                        throw new ArgumentOutOfRangeException(nameof(regionsByColumn));

                    cellToSpan[columnIndex] = spans.Count;
                    spans.Add(GroundSpan(0));

                    // Индекс региона -> RegionId:
                    // -1 -> 0 (NoRegion)
                    //  0 -> 1 (первый регион)
                    //  1 -> 2 (второй регион)
                    spanRegionIds.Add(regionIndex + 1);
                }

                columns[columnIndex] = new CompactHeightfieldColumn
                {
                    FirstSpan = firstSpan,
                    SpanCount = occupied[z, x] ? 1 : 0
                };
            }
        }

        var connectionsBySpan = new List<CompactHeightfieldConnection>[spans.Count];
        for (int i = 0; i < connectionsBySpan.Length; i++)
            connectionsBySpan[i] = new List<CompactHeightfieldConnection>();

        if (connectAdjacentCells)
        {
            for (int x = 0; x < width; x++)
            {
                for (int z = 0; z < depth; z++)
                {
                    int columnIndex = z * width + x;
                    int currentSpan = cellToSpan[columnIndex];
                    if (currentSpan < 0)
                        continue;

                    if (x + 1 < width)
                    {
                        int neighbourColumnIndex = z * width + (x + 1);
                        int neighbourSpan = cellToSpan[neighbourColumnIndex];
                        if (neighbourSpan >= 0)
                        {
                            AddLink(connectionsBySpan, currentSpan, neighbourSpan, NavigationDirection.East);
                            AddLink(connectionsBySpan, neighbourSpan, currentSpan, NavigationDirection.West);
                        }
                    }

                    if (z + 1 < depth)
                    {
                        int neighbourColumnIndex = (z + 1) * width + x;
                        int neighbourSpan = cellToSpan[neighbourColumnIndex];
                        if (neighbourSpan >= 0)
                        {
                            AddLink(connectionsBySpan, currentSpan, neighbourSpan, NavigationDirection.North);
                            AddLink(connectionsBySpan, neighbourSpan, currentSpan, NavigationDirection.South);
                        }
                    }
                }
            }
        }

        BuildConnectionArrays(
            connectionsBySpan,
            out int[] connectionOffsets,
            out CompactHeightfieldConnection[] connections);

        ConnectedHeightfield field = CreateConnectedField(
            width,
            depth,
            columns,
            spans.ToArray(),
            connectionOffsets,
            connections);

        return (field, CreateRegionSet(regionCount, spanRegionIds.ToArray()));
    }

    private static ConnectedHeightfield CreateConnectedField(
        int width,
        int depth,
        CompactHeightfieldColumn[] columns,
        ConnectedHeightfieldSpan[] spans,
        int[] connectionOffsets,
        CompactHeightfieldConnection[] connections,
        float cellSize = 1f,
        float cellHeight = 0.1f,
        Vector3? origin = null)
    {
        return new ConnectedHeightfield
        {
            Width = width,
            Depth = depth,
            CellSize = cellSize,
            CellHeight = cellHeight,
            Origin = origin ?? Vector3.Zero,
            Columns = columns,
            Spans = spans,
            SpanCount = spans.Length,
            ConnectionOffsets = connectionOffsets,
            Connections = connections,
            ConnectionCount = connections.Length
        };
    }

    private static RegionSet CreateRegionSet(int regionCount, int[] spanRegionIds)
    {
        return new RegionSet
        {
            RegionCount = regionCount,
            SpanRegionIds = spanRegionIds
        };
    }

    private static ConnectedHeightfieldSpan GroundSpan(ushort floorHeight)
    {
        return new ConnectedHeightfieldSpan
        {
            FloorHeight = floorHeight,
            SurfaceNormal = Vector3.UnitY
        };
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

    private static void AddLink(
        List<CompactHeightfieldConnection>[] connectionsBySpan,
        int sourceSpanIndex,
        int targetSpanIndex,
        NavigationDirection direction)
    {
        connectionsBySpan[sourceSpanIndex].Add(Link(targetSpanIndex, direction));
    }

    private static void BuildConnectionArrays(
        List<CompactHeightfieldConnection>[] connectionsBySpan,
        out int[] offsets,
        out CompactHeightfieldConnection[] connections)
    {
        offsets = new int[connectionsBySpan.Length + 1];
        int total = 0;

        for (int i = 0; i < connectionsBySpan.Length; i++)
        {
            offsets[i] = total;
            total += connectionsBySpan[i].Count;
        }

        offsets[connectionsBySpan.Length] = total;
        connections = new CompactHeightfieldConnection[total];

        int writeIndex = 0;
        for (int i = 0; i < connectionsBySpan.Length; i++)
        {
            List<CompactHeightfieldConnection> source = connectionsBySpan[i];
            for (int j = 0; j < source.Count; j++)
                connections[writeIndex++] = source[j];
        }
    }

    private static void AssertVertexCoordinates(
        MergedContoursMap map,
        RegionMergedRange range,
        params (int X, int Z)[] expected)
    {
        HashSet<(int X, int Z)> actual = GetUniqueGridCoordinates(map, range);
        Assert.Equal(expected.Length, range.VertexCount);
        Assert.Equal(expected.Length, actual.Count);

        foreach ((int x, int z) in expected)
            Assert.Contains((x, z), actual);
    }

    private static HashSet<(int X, int Z)> GetUniqueGridCoordinates(
        MergedContoursMap map,
        RegionMergedRange range)
    {
        var result = new HashSet<(int X, int Z)>();
        for (int i = range.FirstVertex; i < range.FirstVertex + range.VertexCount; i++)
            result.Add((map.Vertices[i].GridX, map.Vertices[i].GridZ));
        return result;
    }

    private static int CountVerticesAtX(
        MergedContoursMap map,
        RegionMergedRange range,
        int x)
    {
        int count = 0;
        for (int i = range.FirstVertex; i < range.FirstVertex + range.VertexCount; i++)
        {
            if (map.Vertices[i].GridX == x)
                count++;
        }

        return count;
    }

    private static int CountVerticesAtCoordinate(
        MergedContoursMap map,
        RegionMergedRange range,
        int x,
        int z)
    {
        int count = 0;
        for (int i = range.FirstVertex; i < range.FirstVertex + range.VertexCount; i++)
        {
            ContourVertex vertex = map.Vertices[i];
            if (vertex.GridX == x && vertex.GridZ == z)
                count++;
        }

        return count;
    }

    private static int CountVerticesAtY(
        MergedContoursMap map,
        RegionMergedRange range,
        float y)
    {
        int count = 0;
        for (int i = range.FirstVertex; i < range.FirstVertex + range.VertexCount; i++)
        {
            if (MathF.Abs(map.Vertices[i].Position.Y - y) < 0.0001f)
                count++;
        }

        return count;
    }

    private static void AssertConnectionsAreValid(
        MergedContoursMap map,
        RegionMergedRange range,
        int[] expectedSourceSpans)
    {
        for (int i = 0; i < range.ConnectionCount; i++)
        {
            ContourConnection connection = map.Connections[range.FirstConnection + i];

            Assert.InRange(
                connection.StartVertexIndex,
                range.FirstVertex,
                range.FirstVertex + range.VertexCount - 1);

            Assert.InRange(
                connection.EndVertexIndex,
                range.FirstVertex,
                range.FirstVertex + range.VertexCount - 1);

            Assert.NotEqual(connection.StartVertexIndex, connection.EndVertexIndex);

            if (expectedSourceSpans != null)
                Assert.Contains(connection.SourceSpanIndex, expectedSourceSpans);
        }
    }
}
