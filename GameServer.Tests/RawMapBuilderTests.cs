using System;
using System.Collections.Generic;
using System.Numerics;
using Xunit;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CompactHeightfieldGeneration.Models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Connectivity.Meta;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Connectivity.models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Raw;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Regions.Models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Raw.Models;

namespace GameServer.Tests.Navigation.CountourGeneration;

/// <summary>
/// Изолированные тесты RawMapBuilder.
/// Следующие этапы генерации контуров здесь не запускаются.
/// </summary>
public sealed class RawMapBuilderTests
{
    [Fact]
    public void BuildRawCountur_SingleCell_CreatesFourBoundaryEdges()
    {
        var (field, regions) = CreateGrid(
            occupied: new[,] { { true } },
            regionCount: 1,
            regionsByColumn: new[] { 0 });

        using RawContoursMap result = RawMapBuilder.BuildRawCountur(field, regions);

        Assert.Equal(1, result.RegionCount);
        Assert.Equal(8, result.VertexCount);
        Assert.Equal(4, result.ConnectionCount);

        RegionRawRange range = result.Regions[0];
        Assert.Equal(0, range.FirstVertex);
        Assert.Equal(8, range.VertexCount);
        Assert.Equal(0, range.FirstConnection);
        Assert.Equal(4, range.ConnectionCount);

        Assert.Contains("XMinus", GetSides(result, range));
        Assert.Contains("XPlus", GetSides(result, range));
        Assert.Contains("ZMinus", GetSides(result, range));
        Assert.Contains("ZPlus", GetSides(result, range));

        AssertGridBounds(result, range, minX: 0, maxX: 1, minZ: 0, maxZ: 1);
        AssertAllEdgesComeFromSpan(result, range, expectedSpanIndex: 0);
    }

    [Fact]
    public void BuildRawCountur_TwoAdjacentCellsInSameRegion_DoesNotCreateInternalEdges()
    {
        var (field, regions) = CreateGrid(
            occupied: new[,] { { true, true } },
            regionCount: 1,
            regionsByColumn: new[] { 0, 0 });

        using RawContoursMap result = RawMapBuilder.BuildRawCountur(field, regions);

        RegionRawRange range = result.Regions[0];

        // Два соседних квадрата образуют прямоугольник: 6 внешних рёбер.
        Assert.Equal(6, range.ConnectionCount);
        Assert.Equal(12, range.VertexCount);
        Assert.Equal(12, result.VertexCount);
        Assert.Equal(6, result.ConnectionCount);

        Assert.DoesNotContain((0, "XPlus"), GetSpanSides(result, range));
        Assert.DoesNotContain((1, "XMinus"), GetSpanSides(result, range));
        AssertGridBounds(result, range, minX: 0, maxX: 2, minZ: 0, maxZ: 1);
    }

    [Fact]
    public void BuildRawCountur_TwoAdjacentRegions_KeepsSharedBoundaryForBothRegions()
    {
        var (field, regions) = CreateGrid(
            occupied: new[,] { { true, true } },
            regionCount: 2,
            regionsByColumn: new[] { 0, 1 });

        using RawContoursMap result = RawMapBuilder.BuildRawCountur(field, regions);

        Assert.Equal(2, result.RegionCount);
        Assert.Equal(16, result.VertexCount);
        Assert.Equal(8, result.ConnectionCount);

        RegionRawRange first = result.Regions[0];
        RegionRawRange second = result.Regions[1];

        Assert.Equal(4, first.ConnectionCount);
        Assert.Equal(8, first.VertexCount);
        Assert.Equal(4, second.ConnectionCount);
        Assert.Equal(8, second.VertexCount);

        // Общая граница должна присутствовать в обоих регионах:
        // правая сторона первой ячейки и левая сторона второй.
        Assert.Contains((0, "XPlus"), GetSpanSides(result, first));
        Assert.Contains((1, "XMinus"), GetSpanSides(result, second));

        AssertGridBounds(result, first, minX: 0, maxX: 1, minZ: 0, maxZ: 1);
        AssertGridBounds(result, second, minX: 1, maxX: 2, minZ: 0, maxZ: 1);
    }

    [Fact]
    public void BuildRawCountur_TwoByTwoCellsInSameRegion_CreatesEightOuterEdges()
    {
        // regionsByColumn использует тот же порядок, что и Columns:
        // columnIndex = x * Depth + z.
        var (field, regions) = CreateGrid(
            occupied: new[,]
            {
                { true, true },
                { true, true }
            },
            regionCount: 1,
            regionsByColumn: new[] { 0, 0, 0, 0 });

        using RawContoursMap result = RawMapBuilder.BuildRawCountur(field, regions);

        RegionRawRange range = result.Regions[0];
        Assert.Equal(8, range.ConnectionCount);
        Assert.Equal(16, range.VertexCount);
        AssertGridBounds(result, range, minX: 0, maxX: 2, minZ: 0, maxZ: 2);

        // Ни одна из четырёх внутренних сторон не должна попасть в результат.
        HashSet<(int SpanIndex, string Side)> edges = GetSpanSides(result, range);
        Assert.DoesNotContain((0, "XPlus"), edges);
        Assert.DoesNotContain((2, "XMinus"), edges);
        Assert.DoesNotContain((0, "ZPlus"), edges);
        Assert.DoesNotContain((1, "ZMinus"), edges);
        Assert.DoesNotContain((1, "XPlus"), edges);
        Assert.DoesNotContain((3, "XMinus"), edges);
        Assert.DoesNotContain((2, "ZPlus"), edges);
        Assert.DoesNotContain((3, "ZMinus"), edges);
    }

    [Fact]
    public void BuildRawCountur_TwoFloorsInOneColumn_CreatesIndependentBoundaries()
    {
        ConnectedHeightfield field = CreateConnectedField(
            width: 1,
            depth: 1,
            columns: new[]
            {
                new CompactHeightfieldColumn { FirstSpan = 0, SpanCount = 2 }
            },
            spans: new[]
            {
                GroundSpan(10),
                GroundSpan(60)
            },
            connectionOffsets: new[] { 0, 0, 0 },
            connections: Array.Empty<CompactHeightfieldConnection>());

        RegionSet regions = CreateRegionSet(2, new[] { 1, 2 });

        using RawContoursMap result = RawMapBuilder.BuildRawCountur(field, regions);

        Assert.Equal(2, result.RegionCount);
        Assert.Equal(16, result.VertexCount);
        Assert.Equal(8, result.ConnectionCount);

        RegionRawRange lower = result.Regions[0];
        RegionRawRange upper = result.Regions[1];

        Assert.Equal(4, lower.ConnectionCount);
        Assert.Equal(4, upper.ConnectionCount);
        AssertAllEdgesComeFromSpan(result, lower, expectedSpanIndex: 0);
        AssertAllEdgesComeFromSpan(result, upper, expectedSpanIndex: 1);
        AssertAllVerticesHaveY(result, lower, expectedY: 1f);
        AssertAllVerticesHaveY(result, upper, expectedY: 6f);
    }

    [Fact]
    public void BuildRawCountur_NeighborColumnHasTwoFloors_OnlyLinkedSpanLosesSharedEdge()
    {
        // Левая колонка: один нижний этаж.
        // Правая колонка: нижний и верхний этажи.
        // Физическая связь существует только между нижними Span 0 и 1.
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
                GroundSpan(10), // 0: слева, нижний
                GroundSpan(10), // 1: справа, нижний
                GroundSpan(60)  // 2: справа, верхний
            },
            connectionOffsets: new[] { 0, 1, 2, 2 },
            connections: new[]
            {
                Link(1, NavigationDirection.East),
                Link(0, NavigationDirection.West)
            });

        RegionSet regions = CreateRegionSet(2, new[] { 1, 1, 2 });

        using RawContoursMap result = RawMapBuilder.BuildRawCountur(field, regions);

        Assert.Equal(2, result.RegionCount);
        Assert.Equal(20, result.VertexCount);
        Assert.Equal(10, result.ConnectionCount);

        RegionRawRange lowerRegion = result.Regions[0];
        RegionRawRange upperRegion = result.Regions[1];

        // Нижняя поверхность состоит из двух связанных ячеек: 6 рёбер.
        Assert.Equal(6, lowerRegion.ConnectionCount);
        Assert.Equal(12, lowerRegion.VertexCount);
        Assert.DoesNotContain((0, "XPlus"), GetSpanSides(result, lowerRegion));
        Assert.DoesNotContain((1, "XMinus"), GetSpanSides(result, lowerRegion));

        // Верхний этаж не имеет соседа слева и сохраняет все 4 ребра.
        Assert.Equal(4, upperRegion.ConnectionCount);
        AssertAllEdgesComeFromSpan(result, upperRegion, expectedSpanIndex: 2);
        AssertAllVerticesHaveY(result, upperRegion, expectedY: 6f);
    }

    [Fact]
    public void BuildRawCountur_AdjacentSpansWithoutConnection_KeepBothFacingEdges()
    {
        // Геометрически колонки соседние и Span имеют один RegionId,
        // но физической связи в ConnectedHeightfield нет.
        var (field, regions) = CreateGrid(
            occupied: new[,] { { true, true } },
            regionCount: 1,
            regionsByColumn: new[] { 0, 0 },
            connectAdjacentCells: false);

        using RawContoursMap result = RawMapBuilder.BuildRawCountur(field, regions);

        RegionRawRange range = result.Regions[0];
        Assert.Equal(8, range.ConnectionCount);
        Assert.Equal(16, range.VertexCount);
        Assert.Contains((0, "XPlus"), GetSpanSides(result, range));
        Assert.Contains((1, "XMinus"), GetSpanSides(result, range));
    }

    [Fact]
    public void BuildRawCountur_NonZeroOriginAndSlopedSurface_CalculatesWorldPositions()
    {
        Vector3 normal = Vector3.Normalize(new Vector3(0.5f, 1f, 0f));
        ConnectedHeightfield field = CreateConnectedField(
            width: 1,
            depth: 1,
            columns: new[]
            {
                new CompactHeightfieldColumn { FirstSpan = 0, SpanCount = 1 }
            },
            spans: new[]
            {
                new ConnectedHeightfieldSpan
                {
                    FloorHeight = 4,
                    SurfaceNormal = normal
                }
            },
            connectionOffsets: new[] { 0, 0 },
            connections: Array.Empty<CompactHeightfieldConnection>(),
            cellSize: 2f,
            cellHeight: 0.5f,
            origin: new Vector3(10f, 20f, 30f));

        RegionSet regions = CreateRegionSet(1, new[] { 1 });

        using RawContoursMap result = RawMapBuilder.BuildRawCountur(field, regions);

        RegionRawRange range = result.Regions[0];
        Assert.Equal(4, range.ConnectionCount);
        Assert.Equal(8, range.VertexCount);

        const float planeX = 11f;
        const float planeZ = 31f;
        const float planeY = 22f;

        for (int i = range.FirstVertex; i < range.FirstVertex + range.VertexCount; i++)
        {
            RawContourVertex vertex = result.Vertices[i];
            Vector3 position = vertex.Position;

            Assert.Equal(10f + vertex.GridX * 2f, position.X, 4);
            Assert.Equal(30f + vertex.GridZ * 2f, position.Z, 4);

            float expectedY = planeY -
                (normal.X * (position.X - planeX) +
                 normal.Z * (position.Z - planeZ)) / normal.Y;

            Assert.Equal(expectedY, position.Y, 4);
        }
    }

    [Fact]
    public void BuildRawCountur_EmptyGrid_CreatesEmptyRegionRange()
    {
        var (field, regions) = CreateGrid(
            occupied: new[,] { { false, false } },
            regionCount: 1,
            regionsByColumn: new[] { -1, -1 });

        using RawContoursMap result = RawMapBuilder.BuildRawCountur(field, regions);

        Assert.Equal(1, result.RegionCount);
        Assert.Equal(0, result.VertexCount);
        Assert.Equal(0, result.ConnectionCount);
        Assert.Equal(0, result.Regions[0].VertexCount);
        Assert.Equal(0, result.Regions[0].ConnectionCount);
    }

    [Fact]
    public void BuildRawCountur_NonSquareGrid_UsesXTimesDepthColumnIndexing()
    {
        // Width=2, Depth=3. Все ячейки заняты одним регионом.
        // Такой размер выявляет транспонирование индексации колонок.
        var (field, regions) = CreateGrid(
            occupied: new[,]
            {
                { true, true },
                { true, true },
                { true, true }
            },
            regionCount: 1,
            regionsByColumn: new[] { 0, 0, 0, 0, 0, 0 });

        using RawContoursMap result = RawMapBuilder.BuildRawCountur(field, regions);

        RegionRawRange range = result.Regions[0];
        Assert.Equal(10, range.ConnectionCount);
        Assert.Equal(20, range.VertexCount);
        AssertGridBounds(result, range, minX: 0, maxX: 2, minZ: 0, maxZ: 3);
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
            throw new ArgumentException(
                "regionsByColumn must contain one entry per column.",
                nameof(regionsByColumn));

        var columns = new CompactHeightfieldColumn[columnCount];
        var cellToSpan = new int[columnCount];
        Array.Fill(cellToSpan, -1);

        var spans = new List<ConnectedHeightfieldSpan>();
        var spanRegionIds = new List<int>();

        // Columns хранятся в row-major формате:
        // columnIndex = z * width + x.
        //
        // Обход оставляем x -> z, чтобы не менять существующую
        // нумерацию Span в тестах.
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
                        throw new ArgumentOutOfRangeException(
                            nameof(regionsByColumn));

                    cellToSpan[columnIndex] = spans.Count;

                    spans.Add(GroundSpan(0));

                    // Индекс региона -> RegionId.
                    // -1 -> 0 (NoRegion).
                    //  0 -> 1 (первый регион).
                    spanRegionIds.Add(regionIndex + 1);
                }

                columns[columnIndex] = new CompactHeightfieldColumn
                {
                    FirstSpan = firstSpan,
                    SpanCount = occupied[z, x] ? 1 : 0
                };
            }
        }

        var connectionsBySpan =
            new List<CompactHeightfieldConnection>[spans.Count];

        for (int i = 0; i < connectionsBySpan.Length; i++)
            connectionsBySpan[i] =
                new List<CompactHeightfieldConnection>();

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

                    // Сосед по X+.
                    if (x + 1 < width)
                    {
                        int eastColumnIndex = z * width + (x + 1);
                        int neighborSpan = cellToSpan[eastColumnIndex];

                        if (neighborSpan >= 0)
                        {
                            AddLink(
                                connectionsBySpan,
                                currentSpan,
                                neighborSpan,
                                NavigationDirection.East);

                            AddLink(
                                connectionsBySpan,
                                neighborSpan,
                                currentSpan,
                                NavigationDirection.West);
                        }
                    }

                    // Сосед по Z+.
                    if (z + 1 < depth)
                    {
                        int northColumnIndex = (z + 1) * width + x;
                        int neighborSpan = cellToSpan[northColumnIndex];

                        if (neighborSpan >= 0)
                        {
                            AddLink(
                                connectionsBySpan,
                                currentSpan,
                                neighborSpan,
                                NavigationDirection.North);

                            AddLink(
                                connectionsBySpan,
                                neighborSpan,
                                currentSpan,
                                NavigationDirection.South);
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

        return (
            field,
            CreateRegionSet(regionCount, spanRegionIds.ToArray()));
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

    private static HashSet<string> GetSides(RawContoursMap map, RegionRawRange range)
    {
        var result = new HashSet<string>();
        for (int i = 0; i < range.ConnectionCount; i++)
            result.Add(map.Connections[range.FirstConnection + i].Side.ToString());
        return result;
    }

    private static HashSet<(int SpanIndex, string Side)> GetSpanSides(
        RawContoursMap map,
        RegionRawRange range)
    {
        var result = new HashSet<(int SpanIndex, string Side)>();
        for (int i = 0; i < range.ConnectionCount; i++)
        {
            RawContourConnection connection = map.Connections[range.FirstConnection + i];
            result.Add((connection.SourceSpanIndex, connection.Side.ToString()));
        }

        return result;
    }

    private static void AssertAllEdgesComeFromSpan(
        RawContoursMap map,
        RegionRawRange range,
        int expectedSpanIndex)
    {
        for (int i = 0; i < range.ConnectionCount; i++)
        {
            RawContourConnection connection = map.Connections[range.FirstConnection + i];
            Assert.Equal(expectedSpanIndex, connection.SourceSpanIndex);
        }
    }

    private static void AssertAllVerticesHaveY(
        RawContoursMap map,
        RegionRawRange range,
        float expectedY)
    {
        for (int i = range.FirstVertex; i < range.FirstVertex + range.VertexCount; i++)
            Assert.Equal(expectedY, map.Vertices[i].Position.Y, 4);
    }

    private static void AssertGridBounds(
        RawContoursMap map,
        RegionRawRange range,
        float minX,
        float maxX,
        float minZ,
        float maxZ)
    {
        float actualMinX = float.PositiveInfinity;
        float actualMaxX = float.NegativeInfinity;
        float actualMinZ = float.PositiveInfinity;
        float actualMaxZ = float.NegativeInfinity;

        for (int i = range.FirstVertex; i < range.FirstVertex + range.VertexCount; i++)
        {
            RawContourVertex vertex = map.Vertices[i];
            actualMinX = MathF.Min(actualMinX, vertex.GridX);
            actualMaxX = MathF.Max(actualMaxX, vertex.GridX);
            actualMinZ = MathF.Min(actualMinZ, vertex.GridZ);
            actualMaxZ = MathF.Max(actualMaxZ, vertex.GridZ);
        }

        Assert.Equal(minX, actualMinX);
        Assert.Equal(maxX, actualMaxX);
        Assert.Equal(minZ, actualMinZ);
        Assert.Equal(maxZ, actualMaxZ);
    }
}
