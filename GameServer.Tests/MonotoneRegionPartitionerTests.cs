using GameServer.Navigation._TEMP;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CompactHeightfieldGeneration.Models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Connectivity.Meta;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Connectivity.models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Regions.Alghoritms;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Tests
{
    public class MonotoneRegionPartitionerTests
    {
        private const byte GroundArea = 1;
        private const byte WaterArea = 2;

        private readonly MonotoneRegionPartitioner _partitioner = new();

        [Fact]
        public void Partition_EmptyHeightfield_ReturnsZero()
        {
            // Arrange
            ConnectedHeightfield source = CreateField(
                1,
                1,
                new[]
                {
                Array.Empty<SpanSpec>()
                });

            int[] regionIds = Array.Empty<int>();

            // Act
            int regionCount = _partitioner.Partition(source, regionIds);

            // Assert
            Assert.Equal(0, regionCount);
        }

        [Fact]
        public void Partition_SingleWalkableSpan_CreatesOneRegion()
        {
            // Arrange
            ConnectedHeightfield source = CreateField(
                1,
                1,
                new[]
                {
                new[] { Ground() }
                });

            int[] regionIds = new int[source.SpanCount];

            // Act
            int regionCount = _partitioner.Partition(source, regionIds);

            // Assert
            Assert.Equal(1, regionCount);
            Assert.Equal(new[] { 1 }, regionIds);
        }

        [Fact]
        public void Partition_DisconnectedSpans_CreatesSeparateRegions()
        {
            // Arrange
            ConnectedHeightfield source = CreateField(
                3,
                1,
                new[]
                {
                new[] { Ground() },
                Array.Empty<SpanSpec>(),
                new[] { Ground() }
                });

            int[] regionIds = new int[source.SpanCount];

            // Act
            int regionCount = _partitioner.Partition(source, regionIds);

            // Assert
            Assert.Equal(2, regionCount);
            Assert.Equal(new[] { 1, 2 }, regionIds);
        }

        [Fact]
        public void Partition_ContinuousHorizontalSurface_CreatesOneRegion()
        {
            // Arrange
            var connections = new List<ConnectionSpec>();

            AddBidirectionalConnection(
                connections, 0, 0, 1, 0, NavigationDirection.East);

            AddBidirectionalConnection(
                connections, 1, 0, 2, 0, NavigationDirection.East);

            ConnectedHeightfield source = CreateField(
                3,
                1,
                new[]
                {
                new[] { Ground() },
                new[] { Ground() },
                new[] { Ground() }
                },
                connections);

            int[] regionIds = new int[source.SpanCount];

            // Act
            int regionCount = _partitioner.Partition(source, regionIds);

            // Assert
            Assert.Equal(1, regionCount);
            Assert.Equal(new[] { 1, 1, 1 }, regionIds);
        }

        [Fact]
        public void Partition_MultipleFloorsInOneColumn_KeepsFloorsSeparate()
        {
            // Arrange
            ConnectedHeightfield source = CreateField(
                1,
                1,
                new[]
                {
                new[]
                {
                    Ground(0),
                    Ground(20)
                }
                });

            int[] regionIds = new int[source.SpanCount];

            // Act
            int regionCount = _partitioner.Partition(source, regionIds);

            // Assert
            Assert.Equal(2, regionCount);
            Assert.Equal(new[] { 1, 2 }, regionIds);
        }

        [Fact]
        public void Partition_MultipleFloorsInAdjacentColumns_ContinuesMatchingSweeps()
        {
            // Arrange
            var connections = new List<ConnectionSpec>();

            AddBidirectionalConnection(
                connections, 0, 0, 1, 0, NavigationDirection.East);

            AddBidirectionalConnection(
                connections, 0, 1, 1, 1, NavigationDirection.East);

            ConnectedHeightfield source = CreateField(
                2,
                1,
                new[]
                {
                new[]
                {
                    Ground(0),
                    Ground(20)
                },
                new[]
                {
                    Ground(0),
                    Ground(20)
                }
                },
                connections);

            int[] regionIds = new int[source.SpanCount];

            // Act
            int regionCount = _partitioner.Partition(source, regionIds);

            // Assert
            Assert.Equal(2, regionCount);
            Assert.Equal(new[] { 1, 2, 1, 2 }, regionIds);
        }

        [Fact]
        public void Partition_OneSpanConnectedToTwoSpansEast_CreatesSeparateSweeps()
        {
            // Arrange
            var connections = new List<ConnectionSpec>();

            AddBidirectionalConnection(
                connections, 0, 0, 1, 0, NavigationDirection.East);

            AddBidirectionalConnection(
                connections, 0, 0, 1, 1, NavigationDirection.East);

            ConnectedHeightfield source = CreateField(
                2,
                1,
                new[]
                {
                new[] { Ground() },
                new[]
                {
                    Ground(10),
                    Ground(20)
                }
                },
                connections);

            int[] regionIds = new int[source.SpanCount];

            // Act
            int regionCount = _partitioner.Partition(source, regionIds);

            // Assert
            Assert.Equal(3, regionCount);
            Assert.Equal(new[] { 1, 2, 3 }, regionIds);
        }

        [Fact]
        public void Partition_TwoSpansConnectedToOneSpanWest_CreatesSeparateSweeps()
        {
            // Arrange
            var connections = new List<ConnectionSpec>();

            AddBidirectionalConnection(
                connections, 0, 0, 1, 0, NavigationDirection.East);

            AddBidirectionalConnection(
                connections, 0, 1, 1, 0, NavigationDirection.East);

            ConnectedHeightfield source = CreateField(
                2,
                1,
                new[]
                {
                new[]
                {
                    Ground(0),
                    Ground(20)
                },
                new[] { Ground(10) }
                },
                connections);

            int[] regionIds = new int[source.SpanCount];

            // Act
            int regionCount = _partitioner.Partition(source, regionIds);

            // Assert
            Assert.Equal(3, regionCount);
            Assert.Equal(new[] { 1, 2, 3 }, regionIds);
        }

        [Fact]
        public void Partition_NorthConnectionToPreviousRow_ContinuesRegion()
        {
            // Arrange
            var connections = new List<ConnectionSpec>();

            AddBidirectionalConnection(
                connections, 0, 0, 1, 0, NavigationDirection.North);

            ConnectedHeightfield source = CreateField(
                1,
                2,
                new[]
                {
                new[] { Ground(0) },
                new[] { Ground(10) }
                },
                connections);

            int[] regionIds = new int[source.SpanCount];

            // Act
            int regionCount = _partitioner.Partition(source, regionIds);

            // Assert
            Assert.Equal(1, regionCount);
            Assert.Equal(new[] { 1, 1 }, regionIds);
        }

        [Fact]
        public void Partition_PreviousRegionConnectedToMultipleSweeps_CreatesNewRegions()
        {
            // Arrange
            var connections = new List<ConnectionSpec>();

            // Верхняя строка образует один Sweep.
            AddBidirectionalConnection(
                connections, 2, 0, 3, 0, NavigationDirection.East);

            // Нижняя строка: два независимых Sweep,
            // каждый связан с предыдущим регионом.
            AddBidirectionalConnection(
                connections, 0, 0, 2, 0, NavigationDirection.North);

            AddBidirectionalConnection(
                connections, 1, 0, 3, 0, NavigationDirection.North);

            ConnectedHeightfield source = CreateField(
                2,
                2,
                new[]
                {
                new[] { Ground() },
                new[] { Ground() },
                new[] { Ground() },
                new[] { Ground() }
                },
                connections);

            int[] regionIds = new int[source.SpanCount];

            // Act
            int regionCount = _partitioner.Partition(source, regionIds);

            // Assert
            Assert.Equal(3, regionCount);
            Assert.Equal(new[] { 2, 3, 1, 1 }, regionIds);
        }

        [Fact]
        public void Partition_SweepConnectedToMultiplePreviousRegions_CreatesNewRegion()
        {
            // Arrange
            var connections = new List<ConnectionSpec>();

            // Нижняя строка образует один горизонтальный Sweep.
            AddBidirectionalConnection(
                connections, 0, 0, 1, 0, NavigationDirection.East);

            AddBidirectionalConnection(
                connections, 1, 0, 2, 0, NavigationDirection.East);

            // Два раздельных региона предыдущей строки.
            AddBidirectionalConnection(
                connections, 0, 0, 3, 0, NavigationDirection.North);

            AddBidirectionalConnection(
                connections, 2, 0, 5, 0, NavigationDirection.North);

            ConnectedHeightfield source = CreateField(
                3,
                2,
                new[]
                {
                new[] { Ground() },
                new[] { Ground() },
                new[] { Ground() },

                new[] { Ground() },
                Array.Empty<SpanSpec>(),
                new[] { Ground() }
                },
                connections);

            int[] regionIds = new int[source.SpanCount];

            // Act
            int regionCount = _partitioner.Partition(source, regionIds);

            // Assert
            Assert.Equal(3, regionCount);
            Assert.Equal(new[] { 3, 3, 3, 1, 2 }, regionIds);
        }

        [Fact]
        public void Partition_DifferentAreaIds_DoesNotMergeSpans()
        {
            // Arrange
            var connections = new List<ConnectionSpec>();

            AddBidirectionalConnection(
                connections, 0, 0, 1, 0, NavigationDirection.East);

            ConnectedHeightfield source = CreateField(
                2,
                1,
                new[]
                {
                new[] { Ground() },
                new[] { new SpanSpec(WaterArea, 0, 100) }
                },
                connections);

            int[] regionIds = new int[source.SpanCount];

            // Act
            int regionCount = _partitioner.Partition(source, regionIds);

            // Assert
            Assert.Equal(2, regionCount);
            Assert.Equal(new[] { 1, 2 }, regionIds);
        }

        [Fact]
        public void Partition_NullAreaSpans_DoNotReceiveRegion()
        {
            // Arrange
            ConnectedHeightfield source = CreateField(
                1,
                1,
                new[]
                {
                new[]
                {
                    Ground(),
                    new SpanSpec(0, 10, 100),
                    Ground(20)
                }
                });

            int[] regionIds = new int[source.SpanCount];

            // Act
            int regionCount = _partitioner.Partition(source, regionIds);

            // Assert
            Assert.Equal(2, regionCount);
            Assert.Equal(new[] { 1, 0, 2 }, regionIds);
        }

        [Fact]
        public void Partition_EmptyRow_DoesNotBreakProcessing()
        {
            // Arrange
            ConnectedHeightfield source = CreateField(
                1,
                3,
                new[]
                {
                new[] { Ground() },
                Array.Empty<SpanSpec>(),
                new[] { Ground(20) }
                });

            int[] regionIds = new int[source.SpanCount];

            // Act
            int regionCount = _partitioner.Partition(source, regionIds);

            // Assert
            Assert.Equal(2, regionCount);
            Assert.Equal(new[] { 2, 1 }, regionIds);
        }


        [Fact]
        public void Partition_CrossedFloorConnections_FollowsGraphInsteadOfFloorHeight()
        {
            // Arrange
            var connections = new List<ConnectionSpec>();

            // Нижний этаж первой колонки соединён
            // с верхним этажом второй.
            AddBidirectionalConnection(
                connections, 0, 0, 1, 1, NavigationDirection.East);

            // Верхний этаж первой колонки соединён
            // с нижним этажом второй.
            AddBidirectionalConnection(
                connections, 0, 1, 1, 0, NavigationDirection.East);

            ConnectedHeightfield source = CreateField(
                2,
                1,
                new[]
                {
            new[]
            {
                Ground(0),
                Ground(20)
            },
            new[]
            {
                Ground(0),
                Ground(20)
            }
                },
                connections);

            int[] regionIds = new int[source.SpanCount];

            // Act
            int regionCount = _partitioner.Partition(source, regionIds);

            // Assert
            Assert.Equal(2, regionCount);
            Assert.Equal(new[] { 1, 2, 2, 1 }, regionIds);
        }

        [Fact]
        public void Partition_OneSweepWithMultipleNorthContactsToSameRegion_ReusesRegion()
        {
            // Arrange
            var connections = new List<ConnectionSpec>();

            // Соединяем Span верхней строки.
            AddBidirectionalConnection(
                connections, 2, 0, 3, 0, NavigationDirection.East);

            // Соединяем Span нижней строки.
            AddBidirectionalConnection(
                connections, 0, 0, 1, 0, NavigationDirection.East);

            // Вертикальные связи между строками.
            AddBidirectionalConnection(
                connections, 0, 0, 2, 0, NavigationDirection.North);

            AddBidirectionalConnection(
                connections, 1, 0, 3, 0, NavigationDirection.North);

            ConnectedHeightfield source = CreateField(
                2,
                2,
                new[]
                {
            new[] { Ground() },
            new[] { Ground() },
            new[] { Ground() },
            new[] { Ground() }
                },
                connections);

            int[] regionIds = new int[source.SpanCount];

            // Act
            int regionCount = _partitioner.Partition(source, regionIds);

            // Assert
            Assert.Equal(1, regionCount);
            Assert.Equal(new[] { 1, 1, 1, 1 }, regionIds);
        }

        [Fact]
        public void Partition_IndependentSweeps_InheritTheirOwnPreviousRegions()
        {
            // Arrange
            var connections = new List<ConnectionSpec>();

            // Первый независимый участок.
            AddBidirectionalConnection(
                connections, 0, 0, 3, 0, NavigationDirection.North);

            // Второй независимый участок.
            AddBidirectionalConnection(
                connections, 2, 0, 5, 0, NavigationDirection.North);

            ConnectedHeightfield source = CreateField(
                3,
                2,
                new[]
                {
            new[] { Ground() },
            Array.Empty<SpanSpec>(),
            new[] { Ground() },

            new[] { Ground() },
            Array.Empty<SpanSpec>(),
            new[] { Ground() }
                },
                connections);

            int[] regionIds = new int[source.SpanCount];

            // Act
            int regionCount = _partitioner.Partition(source, regionIds);

            // Assert
            Assert.Equal(2, regionCount);
            Assert.Equal(new[] { 1, 2, 1, 2 }, regionIds);
        }


        [Fact]
        public void Partition_ConnectedDifferentAreas_CreatesSeparateRegions()
        {
            // Arrange
            var connections = new List<ConnectionSpec>();

            AddBidirectionalConnection(
                connections, 0, 0, 1, 0, NavigationDirection.East);

            AddBidirectionalConnection(
                connections, 1, 0, 2, 0, NavigationDirection.East);

            ConnectedHeightfield source = CreateField(
                3,
                1,
                new[]
                {
            new[] { Ground() },
            new[] { new SpanSpec(WaterArea, 0, 100) },
            new[] { Ground() }
                },
                connections);

            int[] regionIds = new int[source.SpanCount];

            // Act
            int regionCount = _partitioner.Partition(source, regionIds);

            // Assert
            Assert.Equal(3, regionCount);
            Assert.Equal(new[] { 1, 2, 3 }, regionIds);
        }


        [Fact]
        public void Partition_PreFilledDestination_OverwritesAllSpanIds()
        {
            // Arrange
            ConnectedHeightfield source = CreateField(
                1,
                1,
                new[]
                {
            new[]
            {
                Ground(),
                new SpanSpec(0, 10, 100)
            }
                });

            int[] regionIds =
            {
        777,
        888
    };

            // Act
            int regionCount = _partitioner.Partition(source, regionIds);

            // Assert
            Assert.Equal(1, regionCount);
            Assert.Equal(new[] { 1, 0 }, regionIds);
        }

        [Fact]
        public void Partition_RepeatedExecution_ProducesSameResults()
        {
            // Arrange
            var connections = new List<ConnectionSpec>();

            AddBidirectionalConnection(
                connections, 0, 0, 1, 0, NavigationDirection.East);

            AddBidirectionalConnection(
                connections, 1, 0, 2, 0, NavigationDirection.East);

            ConnectedHeightfield source = CreateField(
                3,
                1,
                new[]
                {
            new[] { Ground() },
            new[] { Ground() },
            new[] { Ground() }
                },
                connections);

            int[] firstResult = new int[source.SpanCount];
            int[] secondResult = new int[source.SpanCount];

            Array.Fill(firstResult, -100);
            Array.Fill(secondResult, 999);

            // Act
            int firstCount = _partitioner.Partition(source, firstResult);
            int secondCount = _partitioner.Partition(source, secondResult);

            // Assert
            Assert.Equal(firstCount, secondCount);
            Assert.Equal(firstResult, secondResult);
        }


        [Fact]
        public void Partition_AllSpansReceiveValidRegionIds()
        {
            // Arrange
            ConnectedHeightfield source = CreateField(
                3,
                2,
                new[]
                {
            new[]
            {
                Ground(0),
                Ground(30)
            },
            new[]
            {
                Ground(0),
                new SpanSpec(WaterArea, 20, 100)
            },
            Array.Empty<SpanSpec>(),

            new[]
            {
                Ground(0),
                new SpanSpec(0, 10, 100)
            },
            new[]
            {
                new SpanSpec(WaterArea, 0, 100)
            },
            new[] { Ground(0) }
                });

            int[] regionIds = new int[source.SpanCount];

            // Act
            int regionCount = _partitioner.Partition(source, regionIds);

            // Assert
            Assert.Equal(source.SpanCount, regionIds.Length);

            var regionAreas = new Dictionary<int, byte>();

            for (int i = 0; i < source.SpanCount; i++)
            {
                byte areaId = source.Spans[i].AreaId;
                int regionId = regionIds[i];

                if (areaId == NavigationArea.Null)
                {
                    Assert.Equal(0, regionId);
                    continue;
                }

                Assert.InRange(regionId, 1, regionCount);

                if (regionAreas.TryGetValue(regionId, out byte existingArea))
                {
                    Assert.Equal(existingArea, areaId);
                }
                else
                {
                    regionAreas.Add(regionId, areaId);
                }
            }

            // Каждый созданный Region действительно содержит Span.
            Assert.Equal(regionCount, regionAreas.Count);
        }

        [Fact]
        public void Partition_DoesNotModifySource()
        {
            // Arrange
            var connections = new List<ConnectionSpec>();

            AddBidirectionalConnection(
                connections, 0, 0, 1, 0, NavigationDirection.East);

            ConnectedHeightfield source = CreateField(
                2,
                1,
                new[]
                {
            new[] { Ground() },
            new[] { Ground(10) }
                },
                connections);

            CompactHeightfieldColumn[] columnsBefore =
                (CompactHeightfieldColumn[])source.Columns.Clone();

            ConnectedHeightfieldSpan[] spansBefore =
                (ConnectedHeightfieldSpan[])source.Spans.Clone();

            int[] offsetsBefore =
                (int[])source.ConnectionOffsets.Clone();

            CompactHeightfieldConnection[] connectionsBefore =
                (CompactHeightfieldConnection[])source.Connections.Clone();

            int[] regionIds = new int[source.SpanCount];

            // Act
            _partitioner.Partition(source, regionIds);

            // Assert
            Assert.Equal(columnsBefore, source.Columns);
            Assert.Equal(spansBefore, source.Spans);
            Assert.Equal(offsetsBefore, source.ConnectionOffsets);
            Assert.Equal(connectionsBefore, source.Connections);
        }


        private static ConnectedHeightfield CreateField(
            int width,
            int depth,
            SpanSpec[][] columnSpans,
            IReadOnlyList<ConnectionSpec> connections = null)
        {
            if (columnSpans.Length != width * depth)
                throw new ArgumentException("Incorrect column count.");

            connections ??= new List<ConnectionSpec>();

            var columns = new CompactHeightfieldColumn[columnSpans.Length];
            var spans = new List<ConnectedHeightfieldSpan>();
            var globalSpanIndices = new int[columnSpans.Length][];

            for (int columnIndex = 0;
                 columnIndex < columnSpans.Length;
                 columnIndex++)
            {
                SpanSpec[] columnData = columnSpans[columnIndex];

                columns[columnIndex] = new CompactHeightfieldColumn
                {
                    FirstSpan = spans.Count,
                    SpanCount = columnData.Length
                };

                globalSpanIndices[columnIndex] =
                    new int[columnData.Length];

                for (int localSpanIndex = 0;
                     localSpanIndex < columnData.Length;
                     localSpanIndex++)
                {
                    SpanSpec spec = columnData[localSpanIndex];

                    int globalSpanIndex = spans.Count;

                    globalSpanIndices[columnIndex][localSpanIndex] =
                        globalSpanIndex;

                    spans.Add(new ConnectedHeightfieldSpan
                    {
                        FloorHeight = spec.FloorHeight,
                        Clearance = spec.Clearance,
                        SurfaceNormal = Vector3.UnitY,
                        AreaId = spec.AreaId
                    });
                }
            }

            var adjacency = new List<CompactHeightfieldConnection>[spans.Count];

            for (int i = 0; i < adjacency.Length; i++)
                adjacency[i] = new List<CompactHeightfieldConnection>();

            foreach (ConnectionSpec connection in connections)
            {
                int fromSpan = globalSpanIndices[
                    connection.FromColumn][connection.FromLocalSpan];

                int toSpan = globalSpanIndices[
                    connection.ToColumn][connection.ToLocalSpan];

                adjacency[fromSpan].Add(new CompactHeightfieldConnection
                {
                    TargetSpanIndex = toSpan,
                    Direction = connection.Direction,
                    SharedClearance = 10
                });
            }

            var offsets = new int[spans.Count + 1];
            var connectionList = new List<CompactHeightfieldConnection>();

            for (int i = 0; i < adjacency.Length; i++)
            {
                offsets[i] = connectionList.Count;
                connectionList.AddRange(adjacency[i]);
            }

            offsets[spans.Count] = connectionList.Count;

            return new ConnectedHeightfield
            {
                Width = width,
                Depth = depth,

                Columns = columns,
                Spans = spans.ToArray(),

                SpanCount = spans.Count,

                ConnectionOffsets = offsets,
                Connections = connectionList.ToArray(),
                ConnectionCount = connectionList.Count
            };
        }

        private static void AddBidirectionalConnection(
            List<ConnectionSpec> connections,
            int fromColumn,
            int fromLocalSpan,
            int toColumn,
            int toLocalSpan,
            NavigationDirection direction)
        {
            connections.Add(new ConnectionSpec(
                fromColumn,
                fromLocalSpan,
                toColumn,
                toLocalSpan,
                direction));

            connections.Add(new ConnectionSpec(
                toColumn,
                toLocalSpan,
                fromColumn,
                fromLocalSpan,
                GetOppositeDirection(direction)));
        }

        private static NavigationDirection GetOppositeDirection(
            NavigationDirection direction)
        {
            return direction switch
            {
                NavigationDirection.North => NavigationDirection.South,
                NavigationDirection.South => NavigationDirection.North,
                NavigationDirection.East => NavigationDirection.West,
                NavigationDirection.West => NavigationDirection.East,
                _ => throw new ArgumentOutOfRangeException(nameof(direction))
            };
        }

        private static SpanSpec Ground(ushort floorHeight = 0)
        {
            return new SpanSpec(GroundArea, floorHeight, 100);
        }

        private readonly record struct SpanSpec(
            byte AreaId,
            ushort FloorHeight,
            ushort Clearance);

        private readonly record struct ConnectionSpec(
            int FromColumn,
            int FromLocalSpan,
            int ToColumn,
            int ToLocalSpan,
            NavigationDirection Direction);
    }
}
