using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CompactHeightfieldGeneration;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CompactHeightfieldGeneration.Models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Voxelization.Models;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Tests
{
    public class CompactHeightfieldBuilderTests
    {
        private const byte NullArea = 0;
        private const byte GroundArea = 1;

        [Fact]
        public void Build_SingleGroundSpan_CreatesCompactSpan()
        {
            // Arrange
            using Heightfield source = CreateHeightfield(
                new[]
                {
                CreateSpan(0, 10, GroundArea)
                });

            // Act
            using CompactHeightfield result =
                CompactHeightfieldBuilder.Build(source);

            // Assert
            Assert.Equal(1, result.SpanCount);

            CompactHeightfieldSpan span = result.Spans[0];

            Assert.Equal(10, span.FloorHeight);
            Assert.Equal(GroundArea, span.AreaId);
            Assert.Equal((ushort)(ushort.MaxValue - 10), span.Clearance);

            Assert.Equal(1, result.Columns[0].SpanCount);
            Assert.Equal(0, result.Columns[0].FirstSpan);
        }

        [Fact]
        public void Build_GroundWithObstacleAbove_CalculatesClearance()
        {
            // Arrange
            using Heightfield source = CreateHeightfield(
                new[]
                {
                CreateSpan(0, 10, GroundArea),
                CreateSpan(20, 30, NullArea)
                });

            // Act
            using CompactHeightfield result =
                CompactHeightfieldBuilder.Build(source);

            // Assert
            Assert.Equal(1, result.SpanCount);

            CompactHeightfieldSpan span = result.Spans[0];

            Assert.Equal(10, span.FloorHeight);
            Assert.Equal(10, span.Clearance);
        }

        [Fact]
        public void Build_MultipleObstacles_CalculatesClearanceToNearestObstacle()
        {
            // Arrange
            using Heightfield source = CreateHeightfield(
                new[]
                {
                CreateSpan(0, 10, GroundArea),
                CreateSpan(20, 25, NullArea),
                CreateSpan(40, 50, NullArea),
                CreateSpan(70, 80, NullArea)
                });

            // Act
            using CompactHeightfield result =
                CompactHeightfieldBuilder.Build(source);

            // Assert
            Assert.Equal(1, result.SpanCount);

            CompactHeightfieldSpan span = result.Spans[0];

            Assert.Equal(10, span.Clearance);
        }

        [Fact]
        public void Build_ObstacleOverlappingGround_CalculatesZeroClearance()
        {
            // Arrange
            using Heightfield source = CreateHeightfield(
                new[]
                {
                CreateSpan(0, 10, GroundArea),
                CreateSpan(8, 20, NullArea)
                });

            // Act
            using CompactHeightfield result =
                CompactHeightfieldBuilder.Build(source);

            // Assert
            Assert.Equal(1, result.SpanCount);
            Assert.Equal(0, result.Spans[0].Clearance);
        }

        [Fact]
        public void Build_ObstacleStartingAtFloorHeight_CalculatesZeroClearance()
        {
            // Arrange
            using Heightfield source = CreateHeightfield(
                new[]
                {
                CreateSpan(0, 10, GroundArea),
                CreateSpan(10, 20, NullArea)
                });

            // Act
            using CompactHeightfield result =
                CompactHeightfieldBuilder.Build(source);

            // Assert
            Assert.Equal(1, result.SpanCount);
            Assert.Equal(0, result.Spans[0].Clearance);
        }

        [Fact]
        public void Build_MultipleGroundSpansInColumn_CreatesMultipleCompactSpans()
        {
            // Arrange
            using Heightfield source = CreateHeightfield(
                new[]
                {
                CreateSpan(0, 10, GroundArea),
                CreateSpan(30, 40, GroundArea),
                CreateSpan(65, 70, NullArea)
                });

            // Act
            using CompactHeightfield result =
                CompactHeightfieldBuilder.Build(source);

            // Assert
            Assert.Equal(2, result.SpanCount);

            CompactHeightfieldSpan first = result.Spans[0];
            CompactHeightfieldSpan second = result.Spans[1];

            Assert.Equal(10, first.FloorHeight);
            Assert.Equal(20, first.Clearance);

            Assert.Equal(40, second.FloorHeight);
            Assert.Equal(25, second.Clearance);

            Assert.Equal(2, result.Columns[0].SpanCount);
            Assert.Equal(0, result.Columns[0].FirstSpan);
        }

        [Fact]
        public void Build_ColumnWithOnlyObstacles_DoesNotCreateCompactSpans()
        {
            // Arrange
            using Heightfield source = CreateHeightfield(
                new[]
                {
                CreateSpan(0, 10, NullArea),
                CreateSpan(20, 30, NullArea)
                });

            // Act
            using CompactHeightfield result =
                CompactHeightfieldBuilder.Build(source);

            // Assert
            Assert.Equal(0, result.SpanCount);
            Assert.Equal(0, result.Columns[0].SpanCount);
        }

        [Fact]
        public void Build_EmptyColumn_DoesNotCreateCompactSpans()
        {
            // Arrange
            using Heightfield source = CreateHeightfield(
                Array.Empty<HeightfieldSpan>());

            // Act
            using CompactHeightfield result =
                CompactHeightfieldBuilder.Build(source);

            // Assert
            Assert.Equal(0, result.SpanCount);
            Assert.Equal(0, result.Columns[0].SpanCount);
        }

        [Fact]
        public void Build_MultipleColumns_PreservesColumnSpanRanges()
        {
            // Arrange
            using Heightfield source = CreateHeightfield(
                new[]
                {
            CreateSpan(0, 10, GroundArea)
                },
                Array.Empty<HeightfieldSpan>(),
                new[]
                {
            CreateSpan(0, 10, GroundArea),
            CreateSpan(30, 40, GroundArea)
                });

            // Act
            using CompactHeightfield result =
                CompactHeightfieldBuilder.Build(source);

            // Assert
            Assert.Equal(3, result.Width);
            Assert.Equal(1, result.Depth);

            Assert.Equal(3, result.SpanCount);

            // Первая колонка: один Span.
            Assert.Equal(0, result.Columns[0].FirstSpan);
            Assert.Equal(1, result.Columns[0].SpanCount);

            // Вторая колонка: пустая.
            Assert.Equal(0, result.Columns[1].SpanCount);

            // Третья колонка: два Span.
            Assert.Equal(1, result.Columns[2].FirstSpan);
            Assert.Equal(2, result.Columns[2].SpanCount);

            // Проверяем содержимое массива.
            Assert.Equal(10, result.Spans[0].FloorHeight);
            Assert.Equal(10, result.Spans[1].FloorHeight);
            Assert.Equal(40, result.Spans[2].FloorHeight);
        }

        [Fact]
        public void Build_NonGroundArea_PreservesAreaId()
        {
            // Arrange
            const byte WaterArea = 2;

            using Heightfield source = CreateHeightfield(
                new[]
                {
                CreateSpan(0, 10, WaterArea)
                });

            // Act
            using CompactHeightfield result =
                CompactHeightfieldBuilder.Build(source);

            // Assert
            Assert.Equal(1, result.SpanCount);
            Assert.Equal(WaterArea, result.Spans[0].AreaId);
        }

        [Fact]
        public void Build_NullSource_ThrowsArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(
                () => CompactHeightfieldBuilder.Build(null));
        }

        [Fact]
        public void Build_GroundSpan_PreservesSurfaceNormal()
        {
            // Arrange
            Vector3 expectedNormal = Vector3.Normalize(
                new Vector3(-1f, 1f, 0f));

            // Здесь используем существующий CreateHeightfield,
            // но создаём HeightfieldSpan с SurfaceNormal.
            using Heightfield source = CreateHeightfield(
                new[]
                {
            new HeightfieldSpan
            {
                Min = 0,
                Max = 10,
                AreaId = GroundArea,
                SurfaceNormal = expectedNormal
            }
                });

            // Act
            using CompactHeightfield result =
                CompactHeightfieldBuilder.Build(source);

            // Assert
            Assert.Equal(1, result.SpanCount);

            AssertNormal(
                expectedNormal,
                result.Spans[0].SurfaceNormal);
        }

        private static void AssertNormal(
    Vector3 expected,
    Vector3 actual,
    float tolerance = 0.0001f)
        {
            Assert.InRange(
                Vector3.Distance(expected, actual),
                0f,
                tolerance);

            Assert.InRange(
                actual.Length(),
                1f - tolerance,
                1f + tolerance);
        }

        private static HeightfieldSpan CreateSpan(
            ushort min,
            ushort max,
            byte areaId)
        {
            return new HeightfieldSpan
            {
                Min = min,
                Max = max,
                AreaId = areaId
            };
        }

        private static Heightfield CreateHeightfield(
            params HeightfieldSpan[][] columnSpans)
        {
            int width = columnSpans.Length;
            int depth = 1;

            int columnCount = width * depth;

            int totalSpanCount = 0;

            foreach (HeightfieldSpan[] spans in columnSpans)
                totalSpanCount += spans.Length;

            HeightfieldColumn[] columns =
                ArrayPool<HeightfieldColumn>.Shared.Rent(columnCount);

            Array.Clear(columns, 0, columnCount);

            HeightfieldSpan[] spansBuffer =
                totalSpanCount > 0
                    ? ArrayPool<HeightfieldSpan>.Shared.Rent(totalSpanCount)
                    : Array.Empty<HeightfieldSpan>();

            int spanIndex = 0;

            for (int i = 0; i < columnCount; i++)
            {
                HeightfieldSpan[] columnSpansArray = columnSpans[i];

                columns[i] = new HeightfieldColumn
                {
                    FirstSpan = spanIndex,
                    SpanCount = columnSpansArray.Length
                };

                Array.Copy(
                    columnSpansArray,
                    0,
                    spansBuffer,
                    spanIndex,
                    columnSpansArray.Length);

                spanIndex += columnSpansArray.Length;
            }

            return new Heightfield
            {
                Columns = columns,
                Spans = spansBuffer,

                Width = width,
                Depth = depth,

                SpanCount = totalSpanCount,

                CellSize = 1f,
                CellHeight = 1f,

                Origin = Vector3.Zero
            };
        }
    }
}
