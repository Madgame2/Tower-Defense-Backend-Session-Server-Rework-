using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CompactHeightfieldGeneration.Models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Connectivity;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Connectivity.Meta;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Connectivity.models;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Tests
{
    public class CompactHeightfieldConnectivityBuilderTests
    {
        private const byte GroundArea = 1;

        [Fact]
        public void Build_TwoAdjacentColumns_CreatesBidirectionalConnections()
        {
            // Arrange
            using CompactHeightfield source = CreateField(
                2, 1,
                new[]
                {
                    CreateSpan(10, 20),
                },
                new[]
                {
                    CreateSpan(10, 20),
                });

            // Act
            using ConnectedHeightfield result =
                CompactHeightfieldConnectivityBuilder.Build(source);

            // Assert
            Assert.Equal(2, result.ConnectionCount);

            // Диапазоны соединений.
            Assert.Equal(0, result.ConnectionOffsets[0]);
            Assert.Equal(1, result.ConnectionOffsets[1]);
            Assert.Equal(2, result.ConnectionOffsets[2]);

            // Span 0 -> Span 1.
            CompactHeightfieldConnection east =
                result.Connections[0];

            Assert.Equal(1, east.TargetSpanIndex);
            Assert.Equal(NavigationDirection.East, east.Direction);
            Assert.Equal((ushort)20, east.SharedClearance);

            // Span 1 -> Span 0.
            CompactHeightfieldConnection west =
                result.Connections[1];

            Assert.Equal(0, west.TargetSpanIndex);
            Assert.Equal(NavigationDirection.West, west.Direction);
            Assert.Equal((ushort)20, west.SharedClearance);
        }

        [Fact]
        public void Build_NoVerticalIntervalOverlap_DoesNotCreateConnections()
        {
            // Arrange
            using CompactHeightfield source = CreateField(
                2, 1,
                new[]
                {
                    CreateSpan(10, 5)
                },
                new[]
                {
                    CreateSpan(20, 5)
                });

            // Act
            using ConnectedHeightfield result =
                CompactHeightfieldConnectivityBuilder.Build(source);

            // Assert
            Assert.Equal(0, result.ConnectionCount);

            Assert.Equal(0, result.ConnectionOffsets[0]);
            Assert.Equal(0, result.ConnectionOffsets[1]);
            Assert.Equal(0, result.ConnectionOffsets[2]);
        }

        [Fact]
        public void Build_TouchingVerticalIntervals_DoesNotCreateConnections()
        {
            // Arrange
            using CompactHeightfield source = CreateField(
                2, 1,
                new[]
                {
                    CreateSpan(10, 10)
                },
                new[]
                {
                    CreateSpan(20, 10)
                });

            // Интервалы:
            // A = [10, 20]
            // B = [20, 30]
            // Общая высота равна нулю.

            // Act
            using ConnectedHeightfield result =
                CompactHeightfieldConnectivityBuilder.Build(source);

            // Assert
            Assert.Equal(0, result.ConnectionCount);
        }

        [Fact]
        public void Build_MultipleSpansInNeighborColumns_MatchesCorrectSurfaces()
        {
            // Arrange
            using CompactHeightfield source = CreateField(
                2, 1,

                // Column 0
                new[]
                {
                    CreateSpan(10, 40), // Span 0: [10, 50]
                    CreateSpan(60, 20)  // Span 1: [60, 80]
                },

                // Column 1
                new[]
                {
                    CreateSpan(20, 35), // Span 2: [20, 55]
                    CreateSpan(65, 10)  // Span 3: [65, 75]
                });

            // Act
            using ConnectedHeightfield result =
                CompactHeightfieldConnectivityBuilder.Build(source);

            // Assert
            Assert.Equal(4, result.SpanCount);
            Assert.Equal(4, result.ConnectionCount);

            // Каждый Span имеет одно соединение.
            Assert.Equal(0, result.ConnectionOffsets[0]);
            Assert.Equal(1, result.ConnectionOffsets[1]);
            Assert.Equal(2, result.ConnectionOffsets[2]);
            Assert.Equal(3, result.ConnectionOffsets[3]);
            Assert.Equal(4, result.ConnectionOffsets[4]);

            // Span 0 -> Span 2.
            Assert.Equal(2, result.Connections[0].TargetSpanIndex);
            Assert.Equal((ushort)30, result.Connections[0].SharedClearance);
            Assert.Equal(
                NavigationDirection.East,
                result.Connections[0].Direction);

            // Span 1 -> Span 3.
            Assert.Equal(3, result.Connections[1].TargetSpanIndex);
            Assert.Equal((ushort)10, result.Connections[1].SharedClearance);
            Assert.Equal(
                NavigationDirection.East,
                result.Connections[1].Direction);

            // Span 2 -> Span 0.
            Assert.Equal(0, result.Connections[2].TargetSpanIndex);
            Assert.Equal((ushort)30, result.Connections[2].SharedClearance);
            Assert.Equal(
                NavigationDirection.West,
                result.Connections[2].Direction);

            // Span 3 -> Span 1.
            Assert.Equal(1, result.Connections[3].TargetSpanIndex);
            Assert.Equal((ushort)10, result.Connections[3].SharedClearance);
            Assert.Equal(
                NavigationDirection.West,
                result.Connections[3].Direction);
        }

        [Fact]
        public void Build_NorthAndSouthNeighbors_CreatesCorrectDirections()
        {
            // Arrange
            using CompactHeightfield source = CreateField(
                1, 2,

                // Column z = 0
                new[]
                {
                    CreateSpan(10, 20)
                },

                // Column z = 1
                new[]
                {
                    CreateSpan(10, 20)
                });

            // Act
            using ConnectedHeightfield result =
                CompactHeightfieldConnectivityBuilder.Build(source);

            // Assert
            Assert.Equal(2, result.ConnectionCount);

            Assert.Equal(1, result.Connections[0].TargetSpanIndex);
            Assert.Equal(
                NavigationDirection.North,
                result.Connections[0].Direction);

            Assert.Equal(0, result.Connections[1].TargetSpanIndex);
            Assert.Equal(
                NavigationDirection.South,
                result.Connections[1].Direction);
        }

        [Fact]
        public void Build_MultipleFloorsInSingleColumn_DoesNotConnectThemDirectly()
        {
            // Arrange
            using CompactHeightfield source = CreateField(
                1, 1,
                new[]
                {
                    CreateSpan(10, 20),
                    CreateSpan(50, 20)
                });

            // Act
            using ConnectedHeightfield result =
                CompactHeightfieldConnectivityBuilder.Build(source);

            // Assert
            Assert.Equal(2, result.SpanCount);
            Assert.Equal(0, result.ConnectionCount);

            Assert.Equal(0, result.ConnectionOffsets[0]);
            Assert.Equal(0, result.ConnectionOffsets[1]);
            Assert.Equal(0, result.ConnectionOffsets[2]);
        }

        [Fact]
        public void Build_ColumnsSeparatedByEmptyColumn_DoesNotConnect()
        {
            // Arrange
            using CompactHeightfield source = CreateField(
                3, 1,

                new[]
                {
                    CreateSpan(10, 20)
                },

                Array.Empty<CompactHeightfieldSpan>(),

                new[]
                {
                    CreateSpan(10, 20)
                });

            // Act
            using ConnectedHeightfield result =
                CompactHeightfieldConnectivityBuilder.Build(source);

            // Assert
            Assert.Equal(0, result.ConnectionCount);
        }

        [Fact]
        public void Build_EmptyColumns_CreatesEmptyConnectionData()
        {
            // Arrange
            using CompactHeightfield source = CreateField(
                2, 1,
                Array.Empty<CompactHeightfieldSpan>(),
                Array.Empty<CompactHeightfieldSpan>());

            // Act
            using ConnectedHeightfield result =
                CompactHeightfieldConnectivityBuilder.Build(source);

            // Assert
            Assert.Equal(0, result.SpanCount);
            Assert.Equal(0, result.ConnectionCount);

            Assert.NotNull(result.ConnectionOffsets);
            Assert.Equal(0, result.ConnectionOffsets[0]);

            Assert.Empty(result.Connections);
        }

        [Fact]
        public void Build_PreservesSourceGeometry()
        {
            // Arrange
            Vector3 normal = Vector3.Normalize(
                new Vector3(-1f, 1f, 0f));

            using CompactHeightfield source = CreateField(
                1, 1,
                new[]
                {
                    CreateSpan(10, 20, normal)
                });

            // Act
            using ConnectedHeightfield result =
                CompactHeightfieldConnectivityBuilder.Build(source);

            // Assert
            Assert.Equal(source.Width, result.Width);
            Assert.Equal(source.Depth, result.Depth);
            Assert.Equal(source.SpanCount, result.SpanCount);

            Assert.Equal(source.CellSize, result.CellSize);
            Assert.Equal(source.CellHeight, result.CellHeight);
            Assert.Equal(source.Origin, result.Origin);

            Assert.Equal(
                source.Spans[0].FloorHeight,
                result.Spans[0].FloorHeight);

            Assert.Equal(
                source.Spans[0].Clearance,
                result.Spans[0].Clearance);

            Assert.Equal(
                source.Spans[0].SurfaceNormal,
                result.Spans[0].SurfaceNormal);

            Assert.Equal(
                source.Spans[0].AreaId,
                result.Spans[0].AreaId);

            // Изменение результата не должно менять источник.
            result.Spans[0].FloorHeight = 100;

            Assert.Equal((ushort)10, source.Spans[0].FloorHeight);
        }

        private static CompactHeightfieldSpan CreateSpan(
            ushort floorHeight,
            ushort clearance,
            Vector3? normal = null)
        {
            return new CompactHeightfieldSpan
            {
                FloorHeight = floorHeight,
                Clearance = clearance,
                SurfaceNormal = normal ?? Vector3.UnitY,
                AreaId = GroundArea
            };
        }

        private static CompactHeightfield CreateField(
            int width,
            int depth,
            params CompactHeightfieldSpan[][] columnSpans)
        {
            int columnCount = checked(width * depth);

            if (columnSpans.Length != columnCount)
                throw new ArgumentException(
                    "Number of columns does not match dimensions.");

            int totalSpanCount = 0;

            foreach (CompactHeightfieldSpan[] spans in columnSpans)
                totalSpanCount += spans.Length;

            CompactHeightfieldColumn[] columns =
                ArrayPool<CompactHeightfieldColumn>.Shared.Rent(columnCount);

            Array.Clear(columns, 0, columnCount);

            CompactHeightfieldSpan[] spanBuffer = totalSpanCount > 0
                ? ArrayPool<CompactHeightfieldSpan>.Shared.Rent(totalSpanCount)
                : Array.Empty<CompactHeightfieldSpan>();

            int spanIndex = 0;

            for (int i = 0; i < columnCount; i++)
            {
                CompactHeightfieldSpan[] currentSpans = columnSpans[i];

                columns[i] = new CompactHeightfieldColumn
                {
                    FirstSpan = spanIndex,
                    SpanCount = currentSpans.Length
                };

                Array.Copy(
                    currentSpans,
                    0,
                    spanBuffer,
                    spanIndex,
                    currentSpans.Length);

                spanIndex += currentSpans.Length;
            }

            return new CompactHeightfield
            {
                Columns = columns,
                Spans = spanBuffer,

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
