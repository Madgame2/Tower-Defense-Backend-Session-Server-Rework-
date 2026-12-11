
using GameServer.Navigation._TEMP;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CompactHeightfieldGeneration;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CompactHeightfieldGeneration.Models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Connectivity;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Connectivity.Meta;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Connectivity.models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Voxelization.Models;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Numerics;
using Xunit;

namespace GameServer.Tests.Navigation.Integration;

public sealed class ConnectedHeightfieldConnectivityIntegrationTests
{
    // ---------------------------------------------------------
    // 1. Одна поверхность соседствует с двумя этажами.
    // ---------------------------------------------------------

    [Fact]
    public void Build_OneSpanAgainstMultipleFloors_ConnectsToEveryAccessibleFloor()
    {
        // Левая колонка:
        //   Floor = 10
        //
        // Правая колонка:
        //   Floor = 60
        //   Floor = 160
        //
        // Расстояние до верхнего этажа составляет 150 voxel units.
        // Несмотря на большую разницу высот, связь должна существовать,
        // так как вертикальное свободное пространство пересекается.

        using ConnectedHeightfield result = BuildConnected(
            new[]
            {
                GroundSpan(0, 10)
            },
            new[]
            {
                GroundSpan(50, 60),
                GroundSpan(150, 160)
            });

        Assert.Equal(3, result.SpanCount);
        Assert.Equal(4, result.ConnectionCount);

        int leftSpan = GetSpanIndex(result, x: 0, localIndex: 0);

        int rightLowerSpan = GetSpanIndex(result, x: 1, localIndex: 0);
        int rightUpperSpan = GetSpanIndex(result, x: 1, localIndex: 1);

        Assert.Equal((ushort)10, result.Spans[leftSpan].FloorHeight);
        Assert.Equal((ushort)60, result.Spans[rightLowerSpan].FloorHeight);
        Assert.Equal((ushort)160, result.Spans[rightUpperSpan].FloorHeight);

        // Один Span должен иметь связь с обоими этажами.
        AssertBidirectionalConnection(
            result,
            leftSpan,
            rightLowerSpan);

        AssertBidirectionalConnection(
            result,
            leftSpan,
            rightUpperSpan);

        // Проверяем, что нет искусственного ограничения по высоте.
        Assert.True(
            Math.Abs(
                result.Spans[leftSpan].FloorHeight -
                result.Spans[rightUpperSpan].FloorHeight) >= 100);
    }


    // ---------------------------------------------------------
    // 2. В обеих соседних колонках по два этажа.
    // ---------------------------------------------------------

    [Fact]
    public void Build_MultipleFloorsInBothColumns_PreservesAllValidConnections()
    {
        // Левая колонка:
        //
        //   A0: Floor = 10
        //   A1: Floor = 110
        //
        // Правая колонка:
        //
        //   B0: Floor = 50
        //   B1: Floor = 150
        //
        // Интервалы свободного пространства:
        //
        //   A0: [10, 100)
        //   A1: [110, Max)
        //
        //   B0: [50, 140)
        //   B1: [150, Max)
        //
        // Допустимые связи:
        //
        //   A0 <-> B0
        //   A1 <-> B0
        //   A1 <-> B1
        //
        // A0 и B1 не должны соединяться:
        // их интервалы свободного пространства не пересекаются.

        using ConnectedHeightfield result = BuildConnected(
            new[]
            {
                GroundSpan(0, 10),
                GroundSpan(100, 110)
            },
            new[]
            {
                GroundSpan(40, 50),
                GroundSpan(140, 150)
            });

        Assert.Equal(4, result.SpanCount);

        int a0 = GetSpanIndex(result, 0, 0);
        int a1 = GetSpanIndex(result, 0, 1);

        int b0 = GetSpanIndex(result, 1, 0);
        int b1 = GetSpanIndex(result, 1, 1);

        Assert.Equal(10, result.Spans[a0].FloorHeight);
        Assert.Equal(110, result.Spans[a1].FloorHeight);

        Assert.Equal(50, result.Spans[b0].FloorHeight);
        Assert.Equal(150, result.Spans[b1].FloorHeight);

        // Нижние поверхности.
        AssertBidirectionalConnection(result, a0, b0);

        // Верхняя поверхность левой колонки может перейти
        // на нижнюю поверхность правой колонки.
        AssertBidirectionalConnection(result, a1, b0);

        // Верхние поверхности.
        AssertBidirectionalConnection(result, a1, b1);

        // Проверяем отсутствие физически невозможного перехода.
        AssertNoConnection(result, a0, b1);
        AssertNoConnection(result, b1, a0);

        // Три двусторонних соединения.
        Assert.Equal(6, result.ConnectionCount);
    }


    // ---------------------------------------------------------
    // 3. Нет общего вертикального свободного пространства.
    // ---------------------------------------------------------

    [Fact]
    public void Build_NoSharedClearance_DoesNotCreateConnection()
    {
        // Левая колонка:
        //
        //   Ground: [0, 10]
        //   Obstacle: [12, 20]
        //
        // Следовательно, свободное пространство над землей:
        //   [10, 12)
        //
        // Правая колонка:
        //
        //   Ground: [40, 50]
        //
        // Свободное пространство начинается значительно выше.
        //
        // Интервалы не пересекаются, поэтому связи быть не должно.

        using ConnectedHeightfield result = BuildConnected(
            new[]
            {
                GroundSpan(0, 10),
                NullSpan(12, 20)
            },
            new[]
            {
                GroundSpan(40, 50)
            });

        Assert.Equal(2, result.SpanCount);

        int leftSpan = GetSpanIndex(result, 0, 0);
        int rightSpan = GetSpanIndex(result, 1, 0);

        AssertNoConnection(result, leftSpan, rightSpan);
        AssertNoConnection(result, rightSpan, leftSpan);

        Assert.Equal(0, result.ConnectionCount);
    }


    // ---------------------------------------------------------
    // Вспомогательные методы.
    // ---------------------------------------------------------

    private static ConnectedHeightfield BuildConnected(
        params HeightfieldSpan[][] columnSpans)
    {
        // Полная последовательность настоящих этапов:
        //
        // Heightfield
        //      |
        // CompactHeightfieldBuilder
        //      |
        // CompactHeightfield
        //      |
        // CompactHeightfieldConnectivityBuilder
        //      |
        // ConnectedHeightfield

        using Heightfield heightfield = CreateHeightfield(columnSpans);

        using CompactHeightfield compact =
            CompactHeightfieldBuilder.Build(heightfield);

        // ConnectivityBuilder создаёт собственные массивы.
        // Поэтому исходный CompactHeightfield можно освободить.
        return CompactHeightfieldConnectivityBuilder.Build(compact);
    }


    private static Heightfield CreateHeightfield(
        HeightfieldSpan[][] columnSpans)
    {
        int width = columnSpans.Length;
        const int depth = 1;

        int totalSpanCount = 0;

        for (int i = 0; i < width; i++)
            totalSpanCount += columnSpans[i].Length;

        HeightfieldColumn[] columns =
            ArrayPool<HeightfieldColumn>.Shared.Rent(width);

        Array.Clear(columns, 0, width);

        HeightfieldSpan[] spans =
            ArrayPool<HeightfieldSpan>.Shared.Rent(
                Math.Max(1, totalSpanCount));

        int nextSpan = 0;

        for (int x = 0; x < width; x++)
        {
            HeightfieldSpan[] source = columnSpans[x];

            columns[x] = new HeightfieldColumn
            {
                FirstSpan = nextSpan,
                SpanCount = source.Length
            };

            Array.Copy(
                source,
                0,
                spans,
                nextSpan,
                source.Length);

            nextSpan += source.Length;
        }

        return new Heightfield
        {
            Width = width,
            Depth = depth,

            CellSize = 1f,
            CellHeight = 0.1f,

            Origin = Vector3.Zero,

            Columns = columns,
            Spans = spans,
            SpanCount = totalSpanCount
        };
    }


    private static HeightfieldSpan GroundSpan(
        ushort min,
        ushort max)
    {
        return new HeightfieldSpan
        {
            Min = min,
            Max = max,
            AreaId = NavigationArea.Ground,
            SurfaceNormal = Vector3.UnitY
        };
    }


    private static HeightfieldSpan NullSpan(
        ushort min,
        ushort max)
    {
        return new HeightfieldSpan
        {
            Min = min,
            Max = max,
            AreaId = NavigationArea.Null,
            SurfaceNormal = Vector3.UnitY
        };
    }


    private static int GetSpanIndex(
        ConnectedHeightfield field,
        int x,
        int localIndex)
    {
        int columnIndex = x;

        CompactHeightfieldColumn column =
            field.Columns[columnIndex];

        Assert.InRange(localIndex, 0, column.SpanCount - 1);

        return column.FirstSpan + localIndex;
    }


    private static void AssertBidirectionalConnection(
        ConnectedHeightfield field,
        int spanA,
        int spanB)
    {
        AssertHasConnection(
            field,
            spanA,
            spanB,
            NavigationDirection.East);

        AssertHasConnection(
            field,
            spanB,
            spanA,
            NavigationDirection.West);
    }


    private static void AssertHasConnection(
        ConnectedHeightfield field,
        int sourceSpan,
        int targetSpan,
        NavigationDirection direction)
    {
        int start = field.ConnectionOffsets[sourceSpan];
        int end = field.ConnectionOffsets[sourceSpan + 1];

        for (int i = start; i < end; i++)
        {
            CompactHeightfieldConnection connection =
                field.Connections[i];

            if (connection.TargetSpanIndex != targetSpan)
                continue;

            Assert.Equal(direction, connection.Direction);

            Assert.True(
                connection.SharedClearance > 0,
                "Connection must have positive shared clearance.");

            return;
        }

        Assert.Fail(
            $"Connection not found: {sourceSpan} -> {targetSpan}, " +
            $"direction: {direction}.");
    }


    private static void AssertNoConnection(
        ConnectedHeightfield field,
        int sourceSpan,
        int targetSpan)
    {
        int start = field.ConnectionOffsets[sourceSpan];
        int end = field.ConnectionOffsets[sourceSpan + 1];

        for (int i = start; i < end; i++)
        {
            Assert.NotEqual(
                targetSpan,
                field.Connections[i].TargetSpanIndex);
        }
    }
}
