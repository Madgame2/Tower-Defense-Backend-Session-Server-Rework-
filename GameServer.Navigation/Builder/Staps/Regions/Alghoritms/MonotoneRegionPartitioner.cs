using GameServer.Navigation._TEMP;
using GameServer.Navigation.Builder.Staps.CompactHeightfieldGeneration.Models;
using GameServer.Navigation.Builder.Staps.Connectivity.Meta;
using GameServer.Navigation.Builder.Staps.Connectivity.models;
using GameServer.Navigation.Builder.Staps.Regions.Alghoritms.Base;
using GameServer.Navigation.Builder.Staps.Regions.Models;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Data.Common;
using System.Text;

namespace GameServer.Navigation.Builder.Staps.Regions.Alghoritms
{
    internal class MonotoneRegionPartitioner : IRegionPartitioner
    {
        private const int NoRegion = 0;
        private const int AmbiguousRegion = -1;

        public int Partition(ConnectedHeightfield source, int[] spanRegionIds)
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(spanRegionIds);

            ValidateInput(source, spanRegionIds);

            if (source.SpanCount == 0)
                return 0;

            int maxRowSpanCount = CalculateMaxRowSpanCount(source);

            SpanSweepData[] rowSpanData = Array.Empty<SpanSweepData>();
            Sweep[] sweeps = Array.Empty<Sweep>();
            int[] regionContactCounts = Array.Empty<int>();
            int[] touchedRegionIds = Array.Empty<int>();




            long walkableSpanCount = 0;
            long nullSpanCount = 0;

            long westNoConnection = 0;
            long westSingleConnection = 0;
            long westMultipleConnections = 0;

            long westSweepContinuation = 0;
            long westReciprocalMismatch = 0;

            long createdRegionsWithoutNorth = 0;
            long createdRegionsWithAmbiguousNorth = 0;
            long createdRegionsWithSharedNorth = 0;

            long reusedRegions = 0;
            long totalSweeps = 0;

            int maxSweepsPerRow = 0;
            int maxCreatedRegionsPerRow = 0;




            try
            {
                rowSpanData = ArrayPool<SpanSweepData>.Shared.Rent(maxRowSpanCount);
                sweeps = ArrayPool<Sweep>.Shared.Rent(checked(maxRowSpanCount + 1));
                regionContactCounts = ArrayPool<int>.Shared.Rent(checked(source.SpanCount + 1));
                touchedRegionIds = ArrayPool<int>.Shared.Rent(source.SpanCount);

                Array.Clear(regionContactCounts, 0, source.SpanCount + 1);

                int regionCount = 0;

                for (int z = source.Depth - 1; z >= 0; z--)
                {
                    GetRowSpanRange(source, z, out int rowSpanStart, out int rowSpanCount);

                    if (rowSpanCount == 0)
                        continue;

                    int sweepCount = 0;
                    int touchedRegionCount = 0;

                    for (int x = 0; x < source.Width; x++)
                    {
                        int columnIndex = z * source.Width + x;

                        CompactHeightfieldColumn column = source.Columns[columnIndex];

                        for (int i = 0; i < column.SpanCount; i++)
                        {
                            int spanIndex = column.FirstSpan + i;
                            int localIndex = spanIndex - rowSpanStart;

                            ConnectedHeightfieldSpan span = source.Spans[spanIndex];

                            if (span.AreaId == NavigationArea.Null)
                            {
                                nullSpanCount++;
                                rowSpanData[localIndex] = default;
                                continue;
                            }
                            walkableSpanCount++;

                            int connectionStart = source.ConnectionOffsets[spanIndex];
                            int connectionEnd = source.ConnectionOffsets[spanIndex + 1];

                            int westConnectionCount = 0;
                            int westNeighborSpanIndex = -1;

                            int eastConnectionCount = 0;
                            int eastNeighborSpanIndex = -1;

                            for (int connectionIndex = connectionStart;
                                 connectionIndex < connectionEnd;
                                 connectionIndex++)
                            {
                                CompactHeightfieldConnection connection = source.Connections[connectionIndex];

                                int neighborSpanIndex = GetTargetSpanIndex(source, connection);

                                ConnectedHeightfieldSpan neighbor = source.Spans[neighborSpanIndex];

                                if (neighbor.AreaId != span.AreaId)
                                    continue;

                                if (connection.Direction == NavigationDirection.West)
                                {
                                    westConnectionCount++;
                                    westNeighborSpanIndex = neighborSpanIndex;
                                }
                                else if (connection.Direction == NavigationDirection.East)
                                {
                                    eastConnectionCount++;
                                    eastNeighborSpanIndex = neighborSpanIndex;
                                }
                            }

                            int sweepId = 0;

                            if (westConnectionCount == 0)
                            {
                                westNoConnection++;
                            }
                            else if (westConnectionCount == 1)
                            {
                                westSingleConnection++;

                                int westLocalIndex =
                                    westNeighborSpanIndex - rowSpanStart;

                                if ((uint)westLocalIndex >= (uint)localIndex)
                                {
                                    throw new InvalidOperationException(
                                        "West connection does not point to an already processed Span.");
                                }

                                SpanSweepData westData =
                                    rowSpanData[westLocalIndex];

                                if (westData.SweepId != 0 &&
                                    westData.EastConnectionCount == 1 &&
                                    westData.EastTargetSpanIndex == spanIndex)
                                {
                                    sweepId = westData.SweepId;
                                    westSweepContinuation++;
                                }
                                else
                                {
                                    westReciprocalMismatch++;
                                }
                            }
                            else
                            {
                                westMultipleConnections++;
                            }

                            if (sweepId == 0)
                            {
                                sweepId = ++sweepCount;
                                sweeps[sweepId] = default;
                            }

                            rowSpanData[localIndex] = new SpanSweepData
                            {
                                SweepId = sweepId,
                                EastConnectionCount = eastConnectionCount,
                                EastTargetSpanIndex = eastNeighborSpanIndex
                            };

                            ref Sweep sweep = ref sweeps[sweepId];

                            for (int connectionIndex = connectionStart;
                                 connectionIndex < connectionEnd;
                                 connectionIndex++)
                            {
                                CompactHeightfieldConnection connection = source.Connections[connectionIndex];

                                if (connection.Direction != NavigationDirection.North)
                                    continue;

                                int neighborSpanIndex = GetTargetSpanIndex(source, connection);

                                ConnectedHeightfieldSpan neighbor = source.Spans[neighborSpanIndex];

                                if (neighbor.AreaId != span.AreaId)
                                    continue;

                                int neighborRegionId = spanRegionIds[neighborSpanIndex];

                                if (neighborRegionId <= 0 || neighborRegionId > regionCount)
                                {
                                    throw new InvalidOperationException(
                                        "North connection points to a Span without a valid RegionId. " +
                                        "Check the scan direction and connectivity.");
                                }

                                if (regionContactCounts[neighborRegionId] == 0)
                                {
                                    touchedRegionIds[touchedRegionCount++] =
                                        neighborRegionId;
                                }

                                regionContactCounts[neighborRegionId]++;

                                if (sweep.NeighborRegionId == NoRegion)
                                {
                                    sweep.NeighborRegionId = neighborRegionId;
                                    sweep.NeighborContactCount = 1;
                                }
                                else if (sweep.NeighborRegionId == neighborRegionId)
                                {
                                    sweep.NeighborContactCount++;
                                }
                                else if (sweep.NeighborRegionId != AmbiguousRegion)
                                {
                                    // Sweep касается нескольких разных регионов.
                                    sweep.NeighborRegionId = AmbiguousRegion;
                                    sweep.NeighborContactCount = 0;
                                }
                            }
                        }
                    }

                    int createdThisRow = 0;

                    totalSweeps += sweepCount;

                    maxSweepsPerRow = Math.Max(
                        maxSweepsPerRow,
                        sweepCount);

                    for (int sweepId = 1; sweepId <= sweepCount; sweepId++)
                    {
                        ref Sweep sweep = ref sweeps[sweepId];

                        int neighborRegionId = sweep.NeighborRegionId;

                        bool canReuseRegion =
                            neighborRegionId > 0 &&
                            regionContactCounts[neighborRegionId] ==
                            sweep.NeighborContactCount;

                        if (canReuseRegion)
                        {
                            sweep.RegionId = neighborRegionId;
                            reusedRegions++;
                        }
                        else
                        {
                            if (neighborRegionId == NoRegion)
                            {
                                createdRegionsWithoutNorth++;
                            }
                            else if (neighborRegionId == AmbiguousRegion)
                            {
                                createdRegionsWithAmbiguousNorth++;
                            }
                            else
                            {
                                createdRegionsWithSharedNorth++;
                            }

                            sweep.RegionId = ++regionCount;
                            createdThisRow++;
                        }
                    }

                    maxCreatedRegionsPerRow = Math.Max(
                        maxCreatedRegionsPerRow,
                        createdThisRow);

                    for (int x = 0; x < source.Width; x++)
                    {
                        int columnIndex = z * source.Width + x;

                        CompactHeightfieldColumn column = source.Columns[columnIndex];

                        for (int i = 0; i < column.SpanCount; i++)
                        {
                            int spanIndex = column.FirstSpan + i;
                            int localIndex = spanIndex - rowSpanStart;

                            ConnectedHeightfieldSpan span = source.Spans[spanIndex];

                            if (span.AreaId == NavigationArea.Null)
                            {
                                spanRegionIds[spanIndex] = NoRegion;
                                continue;
                            }

                            int sweepId = rowSpanData[localIndex].SweepId;

                            if (sweepId <= 0 || sweepId > sweepCount)
                            {
                                throw new InvalidOperationException(
                                    "Walkable Span has an invalid SweepId.");
                            }

                            spanRegionIds[spanIndex] = sweeps[sweepId].RegionId;
                        }
                    }

                    for (int i = 0; i < touchedRegionCount; i++)
                    {
                        int regionId = touchedRegionIds[i];
                        regionContactCounts[regionId] = 0;
                    }
                }


                Console.WriteLine(
    "[RegionPartitioner Debug]\n" +

    $"Walkable Spans: {walkableSpanCount}\n" +
    $"Null Spans: {nullSpanCount}\n" +

    $"Total Sweeps: {totalSweeps}\n" +
    $"Max Sweeps Per Row: {maxSweepsPerRow}\n" +
    $"Max Created Regions Per Row: {maxCreatedRegionsPerRow}\n" +

    $"West No Connection: {westNoConnection}\n" +
    $"West Single Connection: {westSingleConnection}\n" +
    $"West Multiple Connections: {westMultipleConnections}\n" +

    $"West Sweep Continuation: {westSweepContinuation}\n" +
    $"West Reciprocal Mismatch: {westReciprocalMismatch}\n" +

    $"Reused Regions: {reusedRegions}\n" +
    $"Created Without North: {createdRegionsWithoutNorth}\n" +
    $"Created With Ambiguous North: {createdRegionsWithAmbiguousNorth}\n" +
    $"Created With Shared North: {createdRegionsWithSharedNorth}\n" +

    $"Final Region Count: {regionCount}");

                return regionCount;

            }
            finally
            {
                if (rowSpanData.Length > 0)
                    ArrayPool<SpanSweepData>.Shared.Return(rowSpanData);

                if (sweeps.Length > 0)
                    ArrayPool<Sweep>.Shared.Return(sweeps);

                if (regionContactCounts.Length > 0)
                    ArrayPool<int>.Shared.Return(regionContactCounts);

                if (touchedRegionIds.Length > 0)
                    ArrayPool<int>.Shared.Return(touchedRegionIds);
            }

        }

        private int GetTargetSpanIndex(ConnectedHeightfield source, CompactHeightfieldConnection connection)
        {
            int targetSpanIndex = connection.TargetSpanIndex;

            if ((uint)targetSpanIndex >= (uint)source.SpanCount)
            {
                throw new InvalidOperationException(
                    "Connection contains an invalid TargetSpanIndex.");
            }

            return targetSpanIndex;
        }

        private void GetRowSpanRange(ConnectedHeightfield source, int z, out int rowSpanStart, out int rowSpanCount)
        {
            rowSpanStart = -1;
            rowSpanCount = 0;

            int rowStart = z * source.Width;

            for (int x = 0; x < source.Width; x++)
            {
                CompactHeightfieldColumn column =
                    source.Columns[rowStart + x];

                if (column.SpanCount == 0)
                    continue;

                if (rowSpanStart == -1)
                    rowSpanStart = column.FirstSpan;

                rowSpanCount += column.SpanCount;
            }

            if (rowSpanCount == 0)
                rowSpanStart = 0;
        }

        private static int CalculateMaxRowSpanCount(
                ConnectedHeightfield source)
        {
            int maxRowSpanCount = 0;
            int expectedFirstSpan = 0;

            for (int z = 0; z < source.Depth; z++)
            {
                int rowSpanCount = 0;

                for (int x = 0; x < source.Width; x++)
                {
                    int columnIndex = z * source.Width + x;

                    CompactHeightfieldColumn column =
                        source.Columns[columnIndex];

                    if (column.SpanCount == 0)
                        continue;

                    if (column.FirstSpan != expectedFirstSpan)
                    {
                        throw new InvalidOperationException(
                            "Column Span ranges are not contiguous.");
                    }

                    expectedFirstSpan = checked(
                        expectedFirstSpan + column.SpanCount);

                    if (expectedFirstSpan > source.SpanCount)
                    {
                        throw new InvalidOperationException(
                            "Column Span range exceeds SpanCount.");
                    }

                    rowSpanCount = checked(
                        rowSpanCount + column.SpanCount);
                }

                maxRowSpanCount = Math.Max(
                    maxRowSpanCount,
                    rowSpanCount);
            }

            if (expectedFirstSpan != source.SpanCount)
            {
                throw new InvalidOperationException(
                    "Column Span ranges do not match SpanCount.");
            }

            return maxRowSpanCount;
        }

        private static void ValidateInput(
                ConnectedHeightfield source,
                int[] spanRegionIds)
        {
            if (source.SpanCount < 0)
                throw new ArgumentOutOfRangeException(nameof(source.SpanCount));

            if (spanRegionIds.Length < source.SpanCount)
            {
                throw new ArgumentException(
                    "Destination array is smaller than SpanCount.",
                    nameof(spanRegionIds));
            }

            if (source.SpanCount == 0)
            {
                if (source.ConnectionCount != 0)
                    throw new InvalidOperationException(
                        "Empty heightfield cannot contain connections.");

                return;
            }

            if (source.Width <= 0 || source.Depth <= 0)
                throw new InvalidOperationException(
                    "Heightfield dimensions are invalid.");

            if (source.Columns == null ||
                source.Spans == null ||
                source.ConnectionOffsets == null ||
                source.Connections == null)
            {
                throw new InvalidOperationException(
                    "ConnectedHeightfield contains null arrays.");
            }

            int requiredColumnCount = checked(
                source.Width * source.Depth);

            if (source.Columns.Length < requiredColumnCount)
                throw new InvalidOperationException(
                    "Columns array is smaller than Width * Depth.");

            if (source.Spans.Length < source.SpanCount)
                throw new InvalidOperationException(
                    "Spans array is smaller than SpanCount.");

            if (source.ConnectionCount < 0 ||
                source.ConnectionCount > source.Connections.Length)
            {
                throw new InvalidOperationException(
                    "ConnectionCount is invalid.");
            }

            if (source.ConnectionOffsets.Length < source.SpanCount + 1)
                throw new InvalidOperationException(
                    "ConnectionOffsets array is too small.");

            if (source.ConnectionOffsets[0] != 0)
                throw new InvalidOperationException(
                    "ConnectionOffsets must start at zero.");

            int previousOffset = 0;

            for (int i = 0; i < source.SpanCount; i++)
            {
                int start = source.ConnectionOffsets[i];
                int end = source.ConnectionOffsets[i + 1];

                if (start != previousOffset ||
                    end < start ||
                    end > source.ConnectionCount)
                {
                    throw new InvalidOperationException(
                        "ConnectionOffsets contains an invalid range.");
                }

                previousOffset = end;
            }

            if (previousOffset != source.ConnectionCount)
                throw new InvalidOperationException(
                    "ConnectionOffsets does not match ConnectionCount.");
        }
    }
}
