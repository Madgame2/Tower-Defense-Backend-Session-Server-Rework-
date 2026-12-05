using GameServer.Navigation._TEMP;
using GameServer.Navigation.Builder.Interfaces;
using GameServer.Navigation.Builder.Staps.CompactHeightfieldGeneration;
using GameServer.Navigation.Builder.Staps.CompactHeightfieldGeneration.Models;
using GameServer.Navigation.Builder.Staps.Connectivity;
using GameServer.Navigation.Builder.Staps.Connectivity.Meta;
using GameServer.Navigation.Builder.Staps.Connectivity.models;
using GameServer.Navigation.Builder.Staps.CountourGeneration;
using GameServer.Navigation.Builder.Staps.CountourGeneration.Models;
using GameServer.Navigation.Builder.Staps.CountourGeneration.SnapShot;
using GameServer.Navigation.Builder.Staps.Regions;
using GameServer.Navigation.Builder.Staps.Treangulate;
using GameServer.Navigation.Builder.Staps.Treangulate.Models;
using GameServer.Navigation.Builder.Staps.Voxelization;
using GameServer.Navigation.Builder.Staps.Voxelization.Meta;
using GameServer.Navigation.Builder.Staps.Voxelization.Models;
using GameServer.Navigation.Core.Input;
using GameServer.Navigation.NavigationMesh.Data;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder
{
    internal class NavMeshBuildPipeline : INavMeshBuildPipline
    {
        private VoxelizationSettings _voxelizationSettings;
        private ConnectedHeightfieldRegionBuilder _regionBuilder;

        public NavMeshBuildPipeline(
            VoxelizationSettings voxelizationSettings,
            ConnectedHeightfieldRegionBuilder regionBuilder)
        {
            _voxelizationSettings = voxelizationSettings;
            _regionBuilder = regionBuilder;
        }

        public NavMeshData CreateNavMeshData(NavigationChunkData chunkData)
        {
            return ExecuteUntilContours(chunkData, contoursData =>
            {
                var navMeshMap = NavMeshTriangulator.Build(contoursData);

                try
                {
                    return ConvertToNavMeshData(navMeshMap);
                }
                finally
                {
                    navMeshMap.Dispose();
                }
            });
        }

        private static NavMeshData ConvertToNavMeshData(NavMeshMap navMeshMap)
        {
            return navMeshMap.DetachData();
        }

        public NavigationContoursSnapshot CreateContoursSnapshot(NavigationChunkData chunkData)
        {
            return ExecuteUntilContours(
                    chunkData,
                    NavigationContoursSnapshotFactory.Create);
        }

        private T ExecuteUntilContours<T>(
    NavigationChunkData chunkData,
    Func<ContoursMap, T> resultFactory)
        {
            using var rasterizedData =
                HeightfieldRasterizer.Rasterize(
                    chunkData,
                    _voxelizationSettings);

            using var compactData =
                CompactHeightfieldBuilder.Build(rasterizedData);

            using var connectedData =
                CompactHeightfieldConnectivityBuilder.Build(compactData);


            using var regionsData =
                _regionBuilder.Build(connectedData);

            Console.WriteLine(
    $"[Region Debug] RegionCount: {regionsData.RegionCount}");

            using var contoursData = CountourGenerator.Build(
                  connectedData,
                  regionsData);

            return resultFactory(contoursData);
        }

        private static void LogHeightfieldColumn(
    Heightfield source,
    int x,
    int z)
        {
            int columnIndex = z * source.Width + x;

            HeightfieldColumn column =
                source.Columns[columnIndex];

            Console.WriteLine(
                $"[Heightfield Column] ({x}, {z})");

            for (int i = 0; i < column.SpanCount; i++)
            {
                int spanIndex = column.FirstSpan + i;

                HeightfieldSpan span =
                    source.Spans[spanIndex];

                Console.WriteLine(
                    $"Span {spanIndex}: " +
                    $"Area={span.AreaId}, " +
                    $"Min={span.Min}, " +
                    $"Max={span.Max}");
            }

            for (int i = 0; i < column.SpanCount; i++)
            {
                int spanIndex = column.FirstSpan + i;

                HeightfieldSpan ground =
                    source.Spans[spanIndex];

                if (ground.AreaId == NavigationArea.Null)
                    continue;

                int floorHeight = ground.Max;

                for (int j = 0; j < column.SpanCount; j++)
                {
                    if (i == j)
                        continue;

                    HeightfieldSpan other =
                        source.Spans[column.FirstSpan + j];

                    if (other.Min <= floorHeight &&
                        other.Max > floorHeight)
                    {
                        Console.WriteLine(
                            $"[BLOCKED GROUND] " +
                            $"GroundSpan={spanIndex}, " +
                            $"ObstacleSpan={column.FirstSpan + j}, " +
                            $"FloorHeight={floorHeight}, " +
                            $"Obstacle=[{other.Min}, {other.Max}]");
                    }
                }
            }
        }

        private static void LogConnectionReciprocity(
    ConnectedHeightfield source)
        {
            long totalConnections = 0;
            long reciprocalConnections = 0;
            long missingReciprocalConnections = 0;

            long[] missingByDirection = new long[4];

            int loggedExamples = 0;

            for (int spanIndex = 0;
                 spanIndex < source.SpanCount;
                 spanIndex++)
            {
                int start = source.ConnectionOffsets[spanIndex];
                int end = source.ConnectionOffsets[spanIndex + 1];

                for (int i = start; i < end; i++)
                {
                    CompactHeightfieldConnection connection =
                        source.Connections[i];

                    totalConnections++;

                    int targetIndex = connection.TargetSpanIndex;

                    NavigationDirection oppositeDirection =
                        GetOppositeDirection(connection.Direction);

                    int targetStart =
                        source.ConnectionOffsets[targetIndex];

                    int targetEnd =
                        source.ConnectionOffsets[targetIndex + 1];

                    bool reciprocalFound = false;

                    for (int j = targetStart; j < targetEnd; j++)
                    {
                        CompactHeightfieldConnection reverse =
                            source.Connections[j];

                        if (reverse.TargetSpanIndex == spanIndex &&
                            reverse.Direction == oppositeDirection)
                        {
                            reciprocalFound = true;
                            break;
                        }
                    }

                    if (reciprocalFound)
                    {
                        reciprocalConnections++;
                    }
                    else
                    {
                        missingReciprocalConnections++;

                        int directionIndex = connection.Direction switch
                        {
                            NavigationDirection.North => 0,
                            NavigationDirection.South => 1,
                            NavigationDirection.East => 2,
                            NavigationDirection.West => 3,
                            _ => -1
                        };

                        if (directionIndex >= 0)
                            missingByDirection[directionIndex]++;

                        if (loggedExamples < 20)
                        {
                            Console.WriteLine(
                                $"[Missing Reciprocal] " +
                                $"SourceSpan={spanIndex}, " +
                                $"TargetSpan={targetIndex}, " +
                                $"Direction={connection.Direction}, " +
                                $"ExpectedReverse={oppositeDirection}");

                            loggedExamples++;
                        }
                    }
                }
            }

            Console.WriteLine(
                "[Connection Reciprocity Debug]\n" +
                $"Total Connections: {totalConnections}\n" +
                $"Reciprocal: {reciprocalConnections}\n" +
                $"Missing Reciprocal: {missingReciprocalConnections}\n" +
                $"Missing North: {missingByDirection[0]}\n" +
                $"Missing South: {missingByDirection[1]}\n" +
                $"Missing East: {missingByDirection[2]}\n" +
                $"Missing West: {missingByDirection[3]}");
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

                _ => throw new ArgumentOutOfRangeException(
                    nameof(direction),
                    direction,
                    "Unknown navigation direction.")
            };
        }

        private static void LogIsolatedWalkableSpans(
    ConnectedHeightfield source)
        {
            int isolatedCount = 0;
            int isolatedColumnCount = 0;

            int printedSamples = 0;
            const int MaxSamples = 40;

            int zeroClearance = 0;
            int lowClearance = 0;
            int normalClearance = 0;

            ushort minClearance = ushort.MaxValue;
            ushort maxClearance = 0;

            for (int columnIndex = 0;
                 columnIndex < source.Width * source.Depth;
                 columnIndex++)
            {
                CompactHeightfieldColumn column =
                    source.Columns[columnIndex];

                int x = columnIndex % source.Width;
                int z = columnIndex / source.Width;

                bool hasIsolatedSpan = false;

                for (int i = 0; i < column.SpanCount; i++)
                {
                    int spanIndex = column.FirstSpan + i;

                    ConnectedHeightfieldSpan span =
                        source.Spans[spanIndex];

                    if (span.AreaId == NavigationArea.Null)
                        continue;

                    int connectionCount =
                        source.ConnectionOffsets[spanIndex + 1] -
                        source.ConnectionOffsets[spanIndex];

                    if (connectionCount != 0)
                        continue;

                    isolatedCount++;
                    hasIsolatedSpan = true;

                    ushort clearance = span.Clearance;

                    minClearance = Math.Min(minClearance, clearance);
                    maxClearance = Math.Max(maxClearance, clearance);

                    if (clearance == 0)
                        zeroClearance++;
                    else if (clearance <= 4)
                        lowClearance++;
                    else
                        normalClearance++;

                    if (printedSamples < MaxSamples)
                    {
                        Console.WriteLine(
                            $"[Isolated Span] " +
                            $"Index={spanIndex}, " +
                            $"Column=({x},{z}), " +
                            $"FloorHeight={span.FloorHeight}, " +
                            $"Clearance={span.Clearance}, " +
                            $"FreeTop={span.FloorHeight + span.Clearance}");

                        printedSamples++;
                    }
                }


                if (hasIsolatedSpan)
                    isolatedColumnCount++;
            }

            Console.WriteLine(
                $"[Isolated Span Summary]\n" +
                $"Isolated Spans: {isolatedCount}\n" +
                $"Zero Clearance: {zeroClearance}\n" +
                $"Low Clearance (1-4): {lowClearance}\n" +
                $"Normal Clearance (>4): {normalClearance}\n" +
                $"Min Clearance: {minClearance}\n" +
                $"Max Clearance: {maxClearance}");
        }

        private static void LogConnectedComponents(
    ConnectedHeightfield source)
        {
            byte[] visited =
                ArrayPool<byte>.Shared.Rent(source.SpanCount);

            int[] queue =
                ArrayPool<int>.Shared.Rent(source.SpanCount);

            Array.Clear(visited, 0, source.SpanCount);

            int componentCount = 0;
            int walkableSpanCount = 0;

            int isolatedComponents = 0;
            int smallComponents = 0;
            int mediumComponents = 0;
            int largeComponents = 0;
            int hugeComponents = 0;

            int maxComponentSize = 0;

            try
            {
                for (int startSpan = 0;
                     startSpan < source.SpanCount;
                     startSpan++)
                {
                    if (visited[startSpan] != 0)
                        continue;

                    ConnectedHeightfieldSpan start =
                        source.Spans[startSpan];

                    if (start.AreaId == NavigationArea.Null)
                    {
                        visited[startSpan] = 1;
                        continue;
                    }

                    componentCount++;

                    byte areaId = start.AreaId;

                    int head = 0;
                    int tail = 0;

                    queue[tail++] = startSpan;
                    visited[startSpan] = 1;

                    int componentSize = 0;

                    while (head < tail)
                    {
                        int currentSpanIndex = queue[head++];

                        componentSize++;

                        int connectionStart =
                            source.ConnectionOffsets[currentSpanIndex];

                        int connectionEnd =
                            source.ConnectionOffsets[currentSpanIndex + 1];

                        for (int i = connectionStart;
                             i < connectionEnd;
                             i++)
                        {
                            CompactHeightfieldConnection connection =
                                source.Connections[i];

                            int targetIndex = connection.TargetSpanIndex;

                            if ((uint)targetIndex >= (uint)source.SpanCount)
                            {
                                throw new InvalidOperationException(
                                    $"Invalid connection target: {targetIndex}");
                            }

                            if (visited[targetIndex] != 0)
                                continue;

                            ConnectedHeightfieldSpan neighbor =
                                source.Spans[targetIndex];

                            if (neighbor.AreaId != areaId)
                                continue;

                            visited[targetIndex] = 1;

                            queue[tail++] = targetIndex;
                        }
                    }

                    walkableSpanCount += componentSize;

                    maxComponentSize = Math.Max(
                        maxComponentSize,
                        componentSize);

                    if (componentSize == 1)
                        isolatedComponents++;
                    else if (componentSize <= 4)
                        smallComponents++;
                    else if (componentSize <= 16)
                        mediumComponents++;
                    else if (componentSize <= 256)
                        largeComponents++;
                    else
                        hugeComponents++;
                }

                Console.WriteLine(
                    "[Connected Components Debug]\n" +
                    $"Components: {componentCount}\n" +
                    $"Walkable Spans: {walkableSpanCount}\n" +
                    $"Isolated Components (1): {isolatedComponents}\n" +
                    $"Small Components (2-4): {smallComponents}\n" +
                    $"Medium Components (5-16): {mediumComponents}\n" +
                    $"Large Components (17-256): {largeComponents}\n" +
                    $"Huge Components (>256): {hugeComponents}\n" +
                    $"Max Component Size: {maxComponentSize}\n" +
                    $"Average Component Size: " +
                    $"{(componentCount > 0 ? (double)walkableSpanCount / componentCount : 0):F2}");
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(visited);
                ArrayPool<int>.Shared.Return(queue);
            }
        }

        private static void LogConnectivityDirectionStats(
    ConnectedHeightfield source)
        {
            // Для каждого Span сохраняем индекс колонки,
            // в которой он находится.
            int[] spanToColumn = new int[source.SpanCount];

            Array.Fill(spanToColumn, -1);

            int columnCount = source.Width * source.Depth;

            for (int columnIndex = 0;
                 columnIndex < columnCount;
                 columnIndex++)
            {
                CompactHeightfieldColumn column =
                    source.Columns[columnIndex];

                for (int i = 0; i < column.SpanCount; i++)
                {
                    int spanIndex = column.FirstSpan + i;

                    spanToColumn[spanIndex] = columnIndex;
                }
            }

            string[] directionNames =
            {
        "North",
        "South",
        "East",
        "West"
    };

            // [Direction, 0 = SameArea, 1 = DifferentArea]
            long[,] areaCounts = new long[4, 2];

            // [Direction, Delta]
            // 0 = Z + 1
            // 1 = Z - 1
            // 2 = X + 1
            // 3 = X - 1
            // 4 = Same column / unexpected
            long[,] deltaCounts = new long[4, 5];

            long unknownDirections = 0;

            for (int spanIndex = 0;
                 spanIndex < source.SpanCount;
                 spanIndex++)
            {
                int sourceColumnIndex = spanToColumn[spanIndex];

                if (sourceColumnIndex < 0)
                    continue;

                int sourceX = sourceColumnIndex % source.Width;
                int sourceZ = sourceColumnIndex / source.Width;

                ConnectedHeightfieldSpan current =
                    source.Spans[spanIndex];

                int start = source.ConnectionOffsets[spanIndex];
                int end = source.ConnectionOffsets[spanIndex + 1];

                for (int i = start; i < end; i++)
                {
                    CompactHeightfieldConnection connection =
                        source.Connections[i];

                    int directionIndex = connection.Direction switch
                    {
                        NavigationDirection.North => 0,
                        NavigationDirection.South => 1,
                        NavigationDirection.East => 2,
                        NavigationDirection.West => 3,
                        _ => -1
                    };

                    if (directionIndex < 0)
                    {
                        unknownDirections++;
                        continue;
                    }

                    int targetSpanIndex = connection.TargetSpanIndex;

                    int targetColumnIndex = spanToColumn[targetSpanIndex];

                    if (targetColumnIndex < 0)
                        continue;

                    int targetX = targetColumnIndex % source.Width;
                    int targetZ = targetColumnIndex / source.Width;

                    bool sameArea =
                        current.AreaId ==
                        source.Spans[targetSpanIndex].AreaId;

                    areaCounts[directionIndex, sameArea ? 0 : 1]++;

                    int deltaX = targetX - sourceX;
                    int deltaZ = targetZ - sourceZ;

                    int deltaIndex =
                        deltaX == 0 && deltaZ == 1 ? 0 :
                        deltaX == 0 && deltaZ == -1 ? 1 :
                        deltaX == 1 && deltaZ == 0 ? 2 :
                        deltaX == -1 && deltaZ == 0 ? 3 : 4;

                    deltaCounts[directionIndex, deltaIndex]++;
                }
            }

            for (int i = 0; i < 4; i++)
            {
                Console.WriteLine(
                    $"[Connectivity Debug] {directionNames[i]}\n" +
                    $"  Same Area: {areaCounts[i, 0]}\n" +
                    $"  Different Area: {areaCounts[i, 1]}\n" +
                    $"  Target Z + 1: {deltaCounts[i, 0]}\n" +
                    $"  Target Z - 1: {deltaCounts[i, 1]}\n" +
                    $"  Target X + 1: {deltaCounts[i, 2]}\n" +
                    $"  Target X - 1: {deltaCounts[i, 3]}\n" +
                    $"  Unexpected displacement: {deltaCounts[i, 4]}");
            }

            Console.WriteLine(
                $"[Connectivity Debug] Unknown directions: {unknownDirections}");
        }
    }
}
