using System;
using System.Numerics;
using GameServer.Navigation._TEMP;
using GameServer.Navigation.Builder.Voxelization;
using GameServer.Navigation.Builder.Voxelization.Meta;
using GameServer.Navigation.Builder.Voxelization.Models;
using GameServer.Navigation.Core.Geometry.HitBox;
using GameServer.Navigation.Core.Geometry.HitBox.Meta;
using GameServer.Navigation.Core.Geometry.HitBox.Models;
using GameServer.Navigation.Core.Input;
using Xunit;

namespace GameServer.Tests.Navigation.Voxelization;

public sealed class HeightfieldRasterizerTests
{
    private static readonly VoxelizationSettings DefaultSettings = new(1f, 0.5f);

    [Fact]
    public void Rasterize_FlatTerrain_CreatesOneGroundSpanPerColumn()
    {
        // 2x2 cells, поэтому heightmap содержит 3x3 значения.
        float[] heights = new float[3 * 3];
        NavigationChunkData chunk = CreateChunk(2, heights);

        using Heightfield field = HeightfieldRasterizer.Rasterize(
            chunk,
            DefaultSettings);

        Assert.Equal(2, field.Width);
        Assert.Equal(2, field.Depth);
        Assert.Equal(0f, field.Origin.Y);
        Assert.Equal(4, field.SpanCount);

        for (int z = 0; z < field.Depth; z++)
        {
            for (int x = 0; x < field.Width; x++)
            {
                HeightfieldColumn column = GetColumn(field, x, z);

                Assert.Equal(1, column.SpanCount);

                HeightfieldSpan span = GetSpan(field, column, 0);

                Assert.Equal((ushort)0, span.Min);
                Assert.Equal((ushort)1, span.Max);
                Assert.Equal(NavigationArea.Ground, span.AreaId);
                AssertVectorApproximately(Vector3.UnitY, span.SurfaceNormal);
            }
        }
    }

    [Fact]
    public void Rasterize_NegativeTerrainHeight_AlignsOriginDownToCellHeight()
    {
        const int size = 1;
        float[] heights =
        {
            -1.2f, -1.2f,
            -1.2f, -1.2f
        };

        using Heightfield field = HeightfieldRasterizer.Rasterize(
            CreateChunk(size, heights),
            new VoxelizationSettings(1f, 0.5f));

        // floor(-1.2 / 0.5) * 0.5 = -1.5.
        Assert.Equal(-1.5f, field.Origin.Y);
        Assert.Equal(1, field.SpanCount);

        HeightfieldSpan span = field.Spans[field.Columns[0].FirstSpan];

        // Относительно Origin.Y поверхность находится на высоте 0.3 м.
        Assert.Equal((ushort)0, span.Min);
        Assert.Equal((ushort)1, span.Max);
    }

    [Fact]
    public void Rasterize_InclinedPlanarTerrain_ProducesUpwardNormalizedNormal()
    {
        const int size = 1;

        // h(x,z) = x + z. Все четыре точки лежат на одной плоскости.
        float[] heights =
        {
            0f, 1f,
            1f, 2f
        };

        using Heightfield field = HeightfieldRasterizer.Rasterize(
            CreateChunk(size, heights),
            new VoxelizationSettings(1f, 0.5f));

        Assert.Equal(1, field.SpanCount);

        HeightfieldSpan span = field.Spans[field.Columns[0].FirstSpan];

        Assert.True(span.SurfaceNormal.Y > 0f);
        AssertApproximately(1f, span.SurfaceNormal.Length());

        Vector3 expected = Vector3.Normalize(new Vector3(-1f, 1f, -1f));
        AssertVectorApproximately(expected, span.SurfaceNormal);
    }

    [Fact]
    public void Rasterize_TerrainAcrossMultipleCells_PreservesColumnLayout()
    {
        const int size = 3;
        float[] heights = new float[(size + 1) * (size + 1)];

        using Heightfield field = HeightfieldRasterizer.Rasterize(
            CreateChunk(size, heights),
            new VoxelizationSettings(1f, 0.25f));

        Assert.Equal(size, field.Width);
        Assert.Equal(size, field.Depth);
        Assert.Equal(size * size, field.SpanCount);

        int expectedFirstSpan = 0;

        for (int z = 0; z < size; z++)
        {
            for (int x = 0; x < size; x++)
            {
                HeightfieldColumn column = GetColumn(field, x, z);

                Assert.Equal(expectedFirstSpan, column.FirstSpan);
                Assert.Equal(1, column.SpanCount);
                expectedFirstSpan++;
            }
        }
    }

    [Theory]
    [InlineData(0f, 1f)]
    [InlineData(-1f, 1f)]
    [InlineData(1f, 0f)]
    [InlineData(1f, -1f)]
    public void Rasterize_NonPositiveVoxelizationSettings_Throws(
        float cellSize,
        float cellHeight)
    {
        NavigationChunkData chunk = CreateChunk(
            1,
            new float[4]);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            HeightfieldRasterizer.Rasterize(
                chunk,
                new VoxelizationSettings(cellSize, cellHeight)));
    }

    [Fact]
    public void Rasterize_ObstacleOutsideChunk_DoesNotCreateObstacleSpans()
    {
        const int size = 1;

        NavigationObstacleData obstacle = CreateCapsuleObstacle(
            position: new Vector3(5f, 2f, 0.5f),
            height: 1f,
            radius: 0.25f);

        using Heightfield field = HeightfieldRasterizer.Rasterize(
            CreateChunk(size, new float[4], obstacle),
            new VoxelizationSettings(1f, 0.25f));

        Assert.Equal(1, field.SpanCount);

        HeightfieldSpan span = field.Spans[field.Columns[0].FirstSpan];
        Assert.Equal(NavigationArea.Ground, span.AreaId);
    }

    [Fact]
    public void Rasterize_VerticalCapsule_AddsNullAreaSpanToIntersectedColumn()
    {
        const int size = 1;

        NavigationObstacleData obstacle = CreateCapsuleObstacle(
            position: new Vector3(0.5f, 2f, 0.5f),
            height: 1f,
            radius: 0.25f);

        using Heightfield field = HeightfieldRasterizer.Rasterize(
            CreateChunk(size, new float[4], obstacle),
            new VoxelizationSettings(1f, 0.25f));

        HeightfieldColumn column = field.Columns[0];
        Assert.Equal(2, column.SpanCount);

        HeightfieldSpan ground = GetSpanByArea(field, column, NavigationArea.Ground);
        HeightfieldSpan obstacleSpan = GetSpanByArea(field, column, NavigationArea.Null);

        Assert.Equal((ushort)0, ground.Min);
        Assert.Equal((ushort)1, ground.Max);

        // Центральная ось идёт от Y=1.5 до Y=2.5, радиус добавляет 0.25 м.
        // При CellHeight=0.25 получаем [1.25, 2.75] => [5, 11].
        Assert.Equal((ushort)5, obstacleSpan.Min);
        Assert.Equal((ushort)11, obstacleSpan.Max);
        Assert.Equal(Vector3.Zero, obstacleSpan.SurfaceNormal);
    }

    [Fact]
    public void Rasterize_SeparatedObstacles_PreservesMultipleSpansInOneColumn()
    {
        const int size = 1;

        NavigationObstacleData lowerObstacle = CreateCapsuleObstacle(
            position: new Vector3(0.5f, 2f, 0.5f),
            height: 0.5f,
            radius: 0.25f);

        NavigationObstacleData upperObstacle = CreateCapsuleObstacle(
            position: new Vector3(0.5f, 5f, 0.5f),
            height: 0.5f,
            radius: 0.25f);

        using Heightfield field = HeightfieldRasterizer.Rasterize(
            CreateChunk(size, new float[4], lowerObstacle, upperObstacle),
            new VoxelizationSettings(1f, 0.25f));

        HeightfieldColumn column = field.Columns[0];

        // Один span поверхности и два раздельных span препятствий.
        Assert.Equal(3, column.SpanCount);

        HeightfieldSpan ground = GetSpanByArea(
            field,
            column,
            NavigationArea.Ground);

        Assert.Equal((ushort)0, ground.Min);
        Assert.Equal((ushort)1, ground.Max);

        int obstacleSpanCount = 0;
        ushort previousObstacleMax = 0;

        for (int i = 0; i < column.SpanCount; i++)
        {
            HeightfieldSpan span = GetSpan(field, column, i);
            if (span.AreaId != NavigationArea.Null)
                continue;

            if (obstacleSpanCount > 0)
                Assert.True(span.Min > previousObstacleMax);

            previousObstacleMax = span.Max;
            obstacleSpanCount++;
        }

        Assert.Equal(2, obstacleSpanCount);
    }

    [Fact]
    public void Rasterize_CapsuleOnColumnBorder_RasterizesIntoBothNeighborColumns()
    {
        const int size = 2;

        NavigationObstacleData obstacle = CreateCapsuleObstacle(
            position: new Vector3(1f, 2f, 0.5f),
            height: 1f,
            radius: 0.25f);

        using Heightfield field = HeightfieldRasterizer.Rasterize(
            CreateChunk(size, new float[9], obstacle),
            new VoxelizationSettings(1f, 0.25f));

        HeightfieldColumn left = GetColumn(field, 0, 0);
        HeightfieldColumn right = GetColumn(field, 1, 0);
        HeightfieldColumn otherRow = GetColumn(field, 0, 1);

        Assert.Contains(
            GetSpans(field, left),
            span => span.AreaId == NavigationArea.Null);

        Assert.Contains(
            GetSpans(field, right),
            span => span.AreaId == NavigationArea.Null);

        Assert.DoesNotContain(
            GetSpans(field, otherRow),
            span => span.AreaId == NavigationArea.Null);
    }

    private static NavigationChunkData CreateChunk(
        int size,
        float[] heights,
        params NavigationObstacleData[] obstacles)
    {
        return new NavigationChunkData(
            0,
            0,
            size,
            heights,
            new byte[size * size],
            obstacles);
    }

    private static NavigationObstacleData CreateCapsuleObstacle(
        Vector3 position,
        float height,
        float radius)
    {
        CapsuleHitBox capsule = new()
        {
            Center = Vector3.Zero,
            Rotation = Quaternion.Identity,
            Height = height,
            Radius = radius
        };

        HitBoxData hitBox = new()
        {
            hitBoxType = HitBoxType.Capsule,
            CapsuleHitBox = capsule
        };

        return new NavigationObstacleData(position, Quaternion.Identity, hitBox);
    }

    private static HeightfieldColumn GetColumn(
        Heightfield field,
        int x,
        int z)
    {
        return field.Columns[z * field.Width + x];
    }

    private static HeightfieldSpan GetSpan(
        Heightfield field,
        HeightfieldColumn column,
        int localIndex)
    {
        return field.Spans[column.FirstSpan + localIndex];
    }

    private static HeightfieldSpan GetSpanByArea(
        Heightfield field,
        HeightfieldColumn column,
        byte areaId)
    {
        for (int i = 0; i < column.SpanCount; i++)
        {
            HeightfieldSpan span = GetSpan(field, column, i);
            if (span.AreaId == areaId)
                return span;
        }

        throw new Xunit.Sdk.XunitException(
            $"Span with AreaId={areaId} was not found in the column.");
    }

    private static HeightfieldSpan[] GetSpans(
        Heightfield field,
        HeightfieldColumn column)
    {
        HeightfieldSpan[] result = new HeightfieldSpan[column.SpanCount];
        Array.Copy(
            field.Spans,
            column.FirstSpan,
            result,
            0,
            column.SpanCount);
        return result;
    }

    private static void AssertVectorApproximately(
        Vector3 expected,
        Vector3 actual,
        float tolerance = 0.0001f)
    {
        AssertApproximately(expected.X, actual.X, tolerance);
        AssertApproximately(expected.Y, actual.Y, tolerance);
        AssertApproximately(expected.Z, actual.Z, tolerance);
    }

    private static void AssertApproximately(
        float expected,
        float actual,
        float tolerance = 0.0001f)
    {
        Assert.InRange(actual, expected - tolerance, expected + tolerance);
    }
}
