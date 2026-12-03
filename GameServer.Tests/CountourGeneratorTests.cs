using System;
using System.Collections.Generic;
using System.Numerics;
using Xunit;
using GameServer.Navigation.Builder.CompactHeightfieldGeneration;
using GameServer.Navigation.Builder.CountourGeneration;
using GameServer.Navigation.Builder.Connectivity.models;
using GameServer.Navigation.Builder.Regions.Models;
using GameServer.Navigation.Builder.CountourGeneration.Models;
using GameServer.Navigation.Builder.CompactHeightfieldGeneration.Models;
using GameServer.Navigation.Builder.Connectivity.Meta;

namespace GameServer.Tests.Navigation.CountourGeneration;

/// <summary>
/// Интеграционные тесты полного этапа генерации контуров:
/// RawMapBuilder -> ContourMerger -> ContourTracer -> BoundaryExtractor.
/// Входные ConnectedHeightfield и RegionSet собираются вручную,
/// чтобы тестировать именно генерацию контуров, не повторяя предыдущие этапы.
/// </summary>
public sealed class CountourGeneratorTests
{
    [Fact]
    public void Build_SingleCell_CreatesOneClosedOuterContour()
    {
        (ConnectedHeightfield field, RegionSet regions) = CreateFlatGrid(
            occupied: new[,] { { true } },
            regionCount: 1,
            regionByCell: new[] { 0 });

        using ContoursMap result = CountourGenerator.Build(field, regions);

        Assert.Equal(1, result.RegionCount);
        Assert.Equal(1, result.ContourCount);
        Assert.Equal(4, result.VertexCount);

        int contourIndex = GetSingleContourIndex(result, regionId: 0);
        AssertContourBounds(
            result,
            contourIndex,
            minX: 0f,
            maxX: 1f,
            minZ: 0f,
            maxZ: 1f,
            expectedY: 0f);
    }

    [Fact]
    public void Build_TwoAdjacentCellsInSameRegion_RemovesInternalEdge()
    {
        (ConnectedHeightfield field, RegionSet regions) = CreateFlatGrid(
            occupied: new[,] { { true, true } },
            regionCount: 1,
            regionByCell: new[] { 0, 0 });

        using ContoursMap result = CountourGenerator.Build(field, regions);

        Assert.Equal(1, result.RegionCount);
        Assert.Equal(1, result.ContourCount);
        Assert.Equal(4, result.VertexCount);

        int contourIndex = GetSingleContourIndex(result, regionId: 0);
        AssertContourBounds(
            result,
            contourIndex,
            minX: 0f,
            maxX: 2f,
            minZ: 0f,
            maxZ: 1f,
            expectedY: 0f);
    }

    [Fact]
    public void Build_TwoAdjacentRegions_ProducesSeparateContours()
    {
        (ConnectedHeightfield field, RegionSet regions) = CreateFlatGrid(
            occupied: new[,] { { true, true } },
            regionCount: 2,
            regionByCell: new[] { 0, 1 });

        using ContoursMap result = CountourGenerator.Build(field, regions);

        Assert.Equal(2, result.RegionCount);
        Assert.Equal(2, result.ContourCount);
        Assert.Equal(8, result.VertexCount);

        int leftContour = GetSingleContourIndex(result, regionId: 0);
        int rightContour = GetSingleContourIndex(result, regionId: 1);

        AssertContourBounds(
            result,
            leftContour,
            minX: 0f,
            maxX: 1f,
            minZ: 0f,
            maxZ: 1f,
            expectedY: 0f);

        AssertContourBounds(
            result,
            rightContour,
            minX: 1f,
            maxX: 2f,
            minZ: 0f,
            maxZ: 1f,
            expectedY: 0f);
    }

    [Fact]
    public void Build_NeighborColumnContainsTwoFloors_ConnectsOnlyMatchingFloor()
    {
        // Левая колонка: один этаж на FloorHeight=10.
        // Правая колонка: два этажа на FloorHeight=10 и FloorHeight=60.
        // Связь есть только между нижними поверхностями (Span 0 <-> Span 1).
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
                GroundSpan(10),
                GroundSpan(10),
                GroundSpan(60)
            },
            connectionOffsets: new[] { 0, 1, 2, 2 },
            connections: new[]
            {
                Link(targetSpanIndex: 1, direction: NavigationDirection.East),
                Link(targetSpanIndex: 0, direction: NavigationDirection.West)
            });

        RegionSet regions = CreateRegionSet(
            regionCount: 2,
            spanRegionIds: new[] { 0, 0, 1 });

        using ContoursMap result = CountourGenerator.Build(field, regions);

        Assert.Equal(2, result.RegionCount);
        Assert.Equal(2, result.ContourCount);
        Assert.Equal(8, result.VertexCount);

        int lowerContour = GetSingleContourIndex(result, regionId: 0);
        int upperContour = GetSingleContourIndex(result, regionId: 1);

        // Нижняя поверхность объединяет обе колонки.
        AssertContourBounds(
            result,
            lowerContour,
            minX: 0f,
            maxX: 2f,
            minZ: 0f,
            maxZ: 1f,
            expectedY: 1f);

        // Верхняя поверхность остаётся отдельной: соседнего этажа
        // на той же высоте слева нет, и физической связи с ним тоже нет.
        AssertContourBounds(
            result,
            upperContour,
            minX: 1f,
            maxX: 2f,
            minZ: 0f,
            maxZ: 1f,
            expectedY: 6f);
    }

    [Fact]
    public void Build_BothNeighborColumnsContainTwoFloors_DoesNotCrossConnectFloors()
    {
        // В каждой колонке два этажа.
        // Нижние Span соединены только с нижними, верхние — только с верхними.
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
                GroundSpan(10), // 0: левый нижний
                GroundSpan(60), // 1: левый верхний
                GroundSpan(10), // 2: правый нижний
                GroundSpan(60)  // 3: правый верхний
            },
            connectionOffsets: new[] { 0, 1, 2, 3, 4 },
            connections: new[]
            {
                Link(targetSpanIndex: 2, direction: NavigationDirection.East),
                Link(targetSpanIndex: 3, direction: NavigationDirection.East),
                Link(targetSpanIndex: 0, direction: NavigationDirection.West),
                Link(targetSpanIndex: 1, NavigationDirection.West)
            });

        RegionSet regions = CreateRegionSet(
            regionCount: 2,
            spanRegionIds: new[] { 0, 1, 0, 1 });

        using ContoursMap result = CountourGenerator.Build(field, regions);

        Assert.Equal(2, result.RegionCount);
        Assert.Equal(2, result.ContourCount);
        Assert.Equal(8, result.VertexCount);

        int lowerContour = GetSingleContourIndex(result, regionId: 0);
        int upperContour = GetSingleContourIndex(result, regionId: 1);

        AssertContourBounds(
            result,
            lowerContour,
            minX: 0f,
            maxX: 2f,
            minZ: 0f,
            maxZ: 1f,
            expectedY: 1f);

        AssertContourBounds(
            result,
            upperContour,
            minX: 0f,
            maxX: 2f,
            minZ: 0f,
            maxZ: 1f,
            expectedY: 6f);
    }

    [Fact]
    public void Build_RingOfCells_ProducesOuterContourAndHole()
    {
        // 3x3 поверхность с пустой центральной колонкой.
        // Все восемь поверхностей принадлежат одному региону.
        (ConnectedHeightfield field, RegionSet regions) = CreateFlatGrid(
            occupied: new[,]
            {
                { true,  true,  true  },
                { true,  false, true  },
                { true,  true,  true  }
            },
            regionCount: 1,
            regionByCell: new[]
            {
                0, 0, 0,
                0, -1, 0,
                0, 0, 0
            });

        using ContoursMap result = CountourGenerator.Build(field, regions);

        Assert.Equal(1, result.RegionCount);
        Assert.Equal(2, result.ContourCount);
        Assert.Equal(8, result.VertexCount);

        int outerCount = 0;
        int holeCount = 0;

        var region = result.Regions[0];
        for (int i = 0; i < region.ContourCount; i++)
        {
            var contour = result.Contours[region.FirstContour + i];

            if (contour.Type.ToString() == "Outer")
            {
                outerCount++;
                AssertContourBounds(
                    result,
                    region.FirstContour + i,
                    minX: 0f,
                    maxX: 3f,
                    minZ: 0f,
                    maxZ: 3f,
                    expectedY: 0f);
            }
            else if (contour.Type.ToString() == "Hole")
            {
                holeCount++;
                AssertContourBounds(
                    result,
                    region.FirstContour + i,
                    minX: 1f,
                    maxX: 2f,
                    minZ: 1f,
                    maxZ: 2f,
                    expectedY: 0f);
            }
        }

        Assert.Equal(1, outerCount);
        Assert.Equal(1, holeCount);
    }

    [Fact]
    public void Build_NonSquareGrid_UsesCorrectRowMajorColumnIndices()
    {
        // Входные колонки хранятся в row-major порядке:
        // columnIndex = z * Width + x.
        // Прямоугольная сетка нужна, чтобы выявить случайное транспонирование.
        (ConnectedHeightfield field, RegionSet regions) = CreateFlatGrid(
            occupied: new[,]
            {
                { true, true },
                { true, true },
                { true, true }
            },
            regionCount: 1,
            regionByCell: new[] { 0, 0, 0, 0, 0, 0 });

        using ContoursMap result = CountourGenerator.Build(field, regions);

        Assert.Equal(1, result.RegionCount);
        Assert.Equal(1, result.ContourCount);
        Assert.Equal(4, result.VertexCount);

        int contourIndex = GetSingleContourIndex(result, regionId: 0);
        AssertContourBounds(
            result,
            contourIndex,
            minX: 0f,
            maxX: 2f,
            minZ: 0f,
            maxZ: 3f,
            expectedY: 0f);
    }

    private static (ConnectedHeightfield Field, RegionSet Regions) CreateFlatGrid(
        bool[,] occupied,
        int regionCount,
        int[] regionByCell)
    {
        int depth = occupied.GetLength(0);
        int width = occupied.GetLength(1);
        int cellCount = width * depth;

        if (regionByCell == null || regionByCell.Length != cellCount)
            throw new ArgumentException("regionByCell must contain one entry per grid cell.", nameof(regionByCell));

        CompactHeightfieldColumn[] columns = new CompactHeightfieldColumn[cellCount];
        int[] cellToSpan = new int[cellCount];
        Array.Fill(cellToSpan, -1);

        List<ConnectedHeightfieldSpan> spans = new();
        int[] spanRegionIdsBuffer = new int[cellCount];

        for (int z = 0; z < depth; z++)
        {
            for (int x = 0; x < width; x++)
            {
                int cellIndex = GetColumnIndex(x,z,depth);
                int firstSpan = spans.Count;

                if (occupied[z, x])
                {
                    if (regionByCell[cellIndex] < 0 || regionByCell[cellIndex] >= regionCount)
                        throw new ArgumentOutOfRangeException(nameof(regionByCell));

                    cellToSpan[cellIndex] = spans.Count;
                    spanRegionIdsBuffer[spans.Count] = regionByCell[cellIndex];
                    spans.Add(GroundSpan(0));
                }

                columns[cellIndex] = new CompactHeightfieldColumn
                {
                    FirstSpan = firstSpan,
                    SpanCount = occupied[z, x] ? 1 : 0
                };
            }
        }

        List<CompactHeightfieldConnection>[] connectionsBySpan =
            new List<CompactHeightfieldConnection>[spans.Count];

        for (int i = 0; i < connectionsBySpan.Length; i++)
            connectionsBySpan[i] = new List<CompactHeightfieldConnection>();

        // Создаём направленные связи в обе стороны для каждой соседней пары.
        for (int z = 0; z < depth; z++)
        {
            for (int x = 0; x < width; x++)
            {
                int cellIndex = GetColumnIndex(x, z, depth);
                int currentSpan = cellToSpan[cellIndex];

                if (currentSpan < 0)
                    continue;

                // Сосед справа: X + 1.
                if (x + 1 < width)
                {
                    int neighborIndex =
                        GetColumnIndex(x + 1, z, depth);

                    int neighbor = cellToSpan[neighborIndex];

                    if (neighbor >= 0)
                    {
                        AddLink(
                            connectionsBySpan,
                            currentSpan,
                            neighbor,
                            NavigationDirection.East);

                        AddLink(
                            connectionsBySpan,
                            neighbor,
                            currentSpan,
                            NavigationDirection.West);
                    }
                }

                // Сосед сверху: Z + 1.
                if (z + 1 < depth)
                {
                    int neighborIndex =
                        GetColumnIndex(x, z + 1, depth);

                    int neighbor = cellToSpan[neighborIndex];

                    if (neighbor >= 0)
                    {
                        AddLink(
                            connectionsBySpan,
                            currentSpan,
                            neighbor,
                            NavigationDirection.North);

                        AddLink(
                            connectionsBySpan,
                            neighbor,
                            currentSpan,
                            NavigationDirection.South);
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

        int[] regionIds = new int[spans.Count];
        Array.Copy(spanRegionIdsBuffer, regionIds, spans.Count);

        RegionSet regions = CreateRegionSet(regionCount, regionIds);
        return (field, regions);
    }

    private static ConnectedHeightfield CreateConnectedField(
        int width,
        int depth,
        CompactHeightfieldColumn[] columns,
        ConnectedHeightfieldSpan[] spans,
        int[] connectionOffsets,
        CompactHeightfieldConnection[] connections)
    {
        return new ConnectedHeightfield
        {
            Width = width,
            Depth = depth,
            CellSize = 1f,
            CellHeight = 0.1f,
            Origin = Vector3.Zero,
            Columns = columns,
            Spans = spans,
            SpanCount = spans.Length,
            ConnectionOffsets = connectionOffsets,
            Connections = connections,
            ConnectionCount = connections.Length
        };
    }

    private static RegionSet CreateRegionSet(
        int regionCount,
        int[] spanRegionIds)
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
        connectionsBySpan[sourceSpanIndex].Add(
            Link(targetSpanIndex, direction));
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

    private static int GetColumnIndex(int x, int z, int depth)
    {
        return x * depth + z;
    }
    private static int GetSingleContourIndex(ContoursMap map, int regionId)
    {
        int regionIndex = -1;

        for (int i = 0; i < map.RegionCount; i++)
        {
            if (map.Regions[i].RegionId == regionId)
            {
                regionIndex = i;
                break;
            }
        }

        Assert.True(regionIndex >= 0, $"Region {regionId} was not found.");

        var region = map.Regions[regionIndex];
        Assert.Equal(1, region.ContourCount);
        return region.FirstContour;
    }

    private static void AssertContourBounds(
        ContoursMap map,
        int contourIndex,
        float minX,
        float maxX,
        float minZ,
        float maxZ,
        float expectedY)
    {
        var contour = map.Contours[contourIndex];

        Assert.Equal(4, contour.VertexCount);

        float actualMinX = float.PositiveInfinity;
        float actualMaxX = float.NegativeInfinity;
        float actualMinZ = float.PositiveInfinity;
        float actualMaxZ = float.NegativeInfinity;

        for (int i = 0; i < contour.VertexCount; i++)
        {
            Vector3 position = map.Vertices[contour.FirstVertex + i].Position;

            actualMinX = MathF.Min(actualMinX, position.X);
            actualMaxX = MathF.Max(actualMaxX, position.X);
            actualMinZ = MathF.Min(actualMinZ, position.Z);
            actualMaxZ = MathF.Max(actualMaxZ, position.Z);

            Assert.InRange(position.Y, expectedY - 0.0001f, expectedY + 0.0001f);
        }

        Assert.Equal(minX, actualMinX);
        Assert.Equal(maxX, actualMaxX);
        Assert.Equal(minZ, actualMinZ);
        Assert.Equal(maxZ, actualMaxZ);

        Vector3 first = map.Vertices[contour.FirstVertex].Position;
        Vector3 last = map.Vertices[contour.FirstVertex + contour.VertexCount - 1].Position;
        Assert.NotEqual(first, last);
    }
}
