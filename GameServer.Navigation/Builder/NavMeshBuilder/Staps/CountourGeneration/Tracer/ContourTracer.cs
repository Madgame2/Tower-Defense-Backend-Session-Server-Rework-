using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Merge.Models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Tracer.Meta;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Tracer.Models;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Tracer
{
    internal static class ContourTracer
    {
        public static TracedContoursMap Build(
    MergedContoursMap merged)
        {

            int regionCount = merged.RegionCount;

            int[] outgoingByVertex = null;
            int[] incomingByVertex = null;

            byte[] visitedConnections = null;

            int[] regionContourCounts = null;
            int[] regionVertexCounts = null;

            TracedContoursMap tracedMap = null;

            try
            {
                outgoingByVertex =
                    ArrayPool<int>.Shared.Rent(
                        Math.Max(1, merged.VertexCount));

                incomingByVertex =
                    ArrayPool<int>.Shared.Rent(
                        Math.Max(1, merged.VertexCount));

                Array.Fill(
                    outgoingByVertex,
                    -1,
                    0,
                    merged.VertexCount);

                Array.Fill(
                    incomingByVertex,
                    -1,
                    0,
                    merged.VertexCount);


                visitedConnections =
                    ArrayPool<byte>.Shared.Rent(
                        Math.Max(1, merged.ConnectionCount));

                Array.Clear(
                    visitedConnections,
                    0,
                    merged.ConnectionCount);

                regionContourCounts =
                    ArrayPool<int>.Shared.Rent(
                        Math.Max(1, regionCount));

                regionVertexCounts =
                    ArrayPool<int>.Shared.Rent(
                        Math.Max(1, regionCount));


                Array.Clear(regionContourCounts, 0, regionCount);
                Array.Clear(regionVertexCounts, 0, regionCount);

                BuildConnectionLookup(
                    merged,
                    outgoingByVertex,
                    incomingByVertex);

                CountContours(
                    merged,
                    outgoingByVertex,
                    visitedConnections,
                    regionContourCounts,
                    regionVertexCounts);

                tracedMap = AllocateTracedMap(
                    regionContourCounts,
                    regionVertexCounts,
                    regionCount);

                Array.Clear(
                    visitedConnections,
                    0,
                    merged.ConnectionCount);

                BuildContours(
                    merged,
                    tracedMap,
                    outgoingByVertex,
                    visitedConnections);

                TracedContoursMap result = tracedMap;
                tracedMap = null;

                return result;
            }
            catch
            {
                tracedMap?.Dispose();
                throw;
            }
            finally
            {
                if (outgoingByVertex != null)
                    ArrayPool<int>.Shared.Return(outgoingByVertex);

                if (incomingByVertex != null)
                    ArrayPool<int>.Shared.Return(incomingByVertex);

                if (visitedConnections != null)
                    ArrayPool<byte>.Shared.Return(visitedConnections);

                if (regionContourCounts != null)
                    ArrayPool<int>.Shared.Return(regionContourCounts);

                if (regionVertexCounts != null)
                    ArrayPool<int>.Shared.Return(regionVertexCounts);
            }

            throw new NotImplementedException();
        }

        private static void BuildContours(MergedContoursMap merged, TracedContoursMap? traced, int[] outgoingByVertex, byte[] visitedConnections)
        {
            for (int regionId = 0;
            regionId < merged.RegionCount;
            regionId++)
            {
                RegionMergedRange sourceRegion =
                    merged.Regions[regionId];

                TracedRegionRange targetRegion =
                    traced.Regions[regionId];

                int connectionEnd =
                    sourceRegion.FirstConnection +
                    sourceRegion.ConnectionCount;

                int contourWriteIndex =
                    targetRegion.FirstContour;

                int vertexWriteIndex =
                    0;

                for (int i = sourceRegion.FirstConnection;
                     i < connectionEnd;
                     i++)
                {
                    if (visitedConnections[i] != 0)
                        continue;

                    TraceContour(
                        merged,
                        traced,
                        i,
                        sourceRegion,
                        outgoingByVertex,
                        visitedConnections,
                        ref contourWriteIndex,
                        ref vertexWriteIndex);
                }

                if (contourWriteIndex !=
                    targetRegion.FirstContour + targetRegion.ContourCount)
                {
                    throw new InvalidOperationException(
                        $"Contour count mismatch in region {regionId}.");
                }

                if (vertexWriteIndex != sourceRegion.VertexCount)
                {
                    throw new InvalidOperationException(
                        $"Vertex count mismatch in region {regionId}.");
                }
            }
        }

        private static TracedContoursMap? AllocateTracedMap(int[] regionContourCounts, int[] regionVertexCounts, int regionCount)
        {
            TracedRegionRange[] regions = null;
            TracedContourRange[] contours = null;
            TracedContourVertex[] vertices = null;
            TracedContourEdge[] edges = null;

            try
            {
                int totalContourCount = 0;
                int totalVertexCount = 0;

                for (int i = 0; i < regionCount; i++)
                {
                    totalContourCount =
                        checked(totalContourCount + regionContourCounts[i]);

                    totalVertexCount =
                        checked(totalVertexCount + regionVertexCounts[i]);
                }

                regions =
                    ArrayPool<TracedRegionRange>.Shared.Rent(
                        Math.Max(1, regionCount));

                contours =
                    ArrayPool<TracedContourRange>.Shared.Rent(
                        Math.Max(1, totalContourCount));

                vertices =
                    ArrayPool<TracedContourVertex>.Shared.Rent(
                        Math.Max(1, totalVertexCount));

                edges = ArrayPool<TracedContourEdge>.Shared.Rent(
                        Math.Max(1, totalVertexCount));

                int contourOffset = 0;

                for (int i = 0; i < regionCount; i++)
                {
                    regions[i] = new TracedRegionRange
                    {
                        FirstContour = contourOffset,
                        ContourCount = regionContourCounts[i]
                    };

                    contourOffset += regionContourCounts[i];
                }

                var map = new TracedContoursMap
                {
                    Regions = regions,
                    Contours = contours,
                    Vertices = vertices,
                    Edges = edges,


                    RegionCount = regionCount,
                    ContourCount = totalContourCount,
                    VertexCount = totalVertexCount
                };

                regions = null;
                contours = null;
                vertices = null;
                edges = null;

                return map;
            }
            finally
            {
                if (regions != null)
                    ArrayPool<TracedRegionRange>.Shared.Return(regions);

                if (contours != null)
                    ArrayPool<TracedContourRange>.Shared.Return(contours);

                if (vertices != null)
                    ArrayPool<TracedContourVertex>.Shared.Return(vertices);

                if (edges != null)
                    ArrayPool<TracedContourEdge>.Shared.Return(edges);
            }
        }

        private static void CountContours(MergedContoursMap merged, int[] outgoingByVertex, byte[] visitedConnections, int[] regionContourCounts, int[] regionVertexCounts)
        {
            int totalVisitedConnections = 0;

            for (int regionId = 0;
                 regionId < merged.RegionCount;
                 regionId++)
            {
                RegionMergedRange region =
                    merged.Regions[regionId];

                int connectionEnd =
                    region.FirstConnection + region.ConnectionCount;

                for (int i = region.FirstConnection;
                     i < connectionEnd;
                     i++)
                {
                    if (visitedConnections[i] != 0)
                        continue;

                    int contourVertexCount = CountContour(
                        merged,
                        i,
                        region,
                        outgoingByVertex,
                        visitedConnections);

                    regionContourCounts[regionId]++;
                    regionVertexCounts[regionId] += contourVertexCount;

                    totalVisitedConnections += contourVertexCount;
                }
            }

            // Для замкнутого графа каждое ребро должно принадлежать
            // ровно одному контуру и давать одну вершину.
            if (totalVisitedConnections != merged.ConnectionCount)
            {
                throw new InvalidOperationException(
                    "Not all connections were assigned to contours.");
            }
        }

        private static void BuildConnectionLookup(MergedContoursMap merged, int[] outgoingByVertex, int[] incomingByVertex)
        {
            for (int regionId = 0;
             regionId < merged.RegionCount;
             regionId++)
            {
                RegionMergedRange region =
                    merged.Regions[regionId];

                ValidateRegionRange(
                    merged,
                    region);

                int vertexEnd =
                    region.FirstVertex + region.VertexCount;

                int connectionEnd =
                    region.FirstConnection + region.ConnectionCount;

                // Записываем связи.
                for (int i = region.FirstConnection;
                     i < connectionEnd;
                     i++)
                {
                    ContourConnection connection =
                        merged.Connections[i];

                    int start = connection.StartVertexIndex;
                    int end = connection.EndVertexIndex;

                    if (start < region.FirstVertex ||
                        start >= vertexEnd ||
                        end < region.FirstVertex ||
                        end >= vertexEnd)
                    {
                        throw new InvalidOperationException(
                            $"Connection {i} references a vertex outside region {regionId}.");
                    }

                    if (start == end)
                    {
                        throw new InvalidOperationException(
                            $"Connection {i} has identical start and end vertices.");
                    }

                    if (outgoingByVertex[start] != -1)
                    {
                        throw new InvalidOperationException(
                            $"Vertex {start} has multiple outgoing connections.");
                    }

                    if (incomingByVertex[end] != -1)
                    {
                        throw new InvalidOperationException(
                            $"Vertex {end} has multiple incoming connections.");
                    }

                    outgoingByVertex[start] = i;
                    incomingByVertex[end] = i;
                }

                // Проверяем, что каждая вершина участвует
                // в замкнутой последовательности.
                for (int i = region.FirstVertex;
                     i < vertexEnd;
                     i++)
                {
                    if (outgoingByVertex[i] == -1)
                    {
                        throw new InvalidOperationException(
                            $"Vertex {i} has no outgoing connection.");
                    }

                    if (incomingByVertex[i] == -1)
                    {
                        throw new InvalidOperationException(
                            $"Vertex {i} has no incoming connection.");
                    }
                }
            }
        }

        private static int CountContour(
        MergedContoursMap merged,
        int startConnection,
        RegionMergedRange region,
        int[] outgoingByVertex,
        byte[] visitedConnections)
        {
            int currentConnection = startConnection;
            int vertexCount = 0;

            int connectionEnd =
                region.FirstConnection + region.ConnectionCount;

            while (true)
            {
                if (currentConnection < region.FirstConnection ||
                    currentConnection >= connectionEnd)
                {
                    throw new InvalidOperationException(
                        "Contour traversal left its region.");
                }

                if (visitedConnections[currentConnection] != 0)
                {
                    if (currentConnection == startConnection)
                        break;

                    throw new InvalidOperationException(
                        "Contour traversal entered an already visited connection.");
                }

                visitedConnections[currentConnection] = 1;
                vertexCount++;

                ContourConnection connection =
                    merged.Connections[currentConnection];

                currentConnection =
                    outgoingByVertex[connection.EndVertexIndex];

                if (currentConnection == startConnection)
                    break;

                if (vertexCount > region.ConnectionCount)
                {
                    throw new InvalidOperationException(
                        "Contour traversal exceeded the region connection count.");
                }
            }

            if (vertexCount < 3)
            {
                throw new InvalidOperationException(
                    "A contour must contain at least three vertices.");
            }

            return vertexCount;
        }

        private static void ValidateRegionRange(
            MergedContoursMap merged,
            RegionMergedRange region)
        {
            if (region.FirstVertex < 0 ||
                region.VertexCount < 0 ||
                region.FirstVertex > merged.VertexCount - region.VertexCount)
            {
                throw new InvalidOperationException(
                    "Invalid vertex range in MergedContoursMap.");
            }

            if (region.FirstConnection < 0 ||
                region.ConnectionCount < 0 ||
                region.FirstConnection >
                    merged.ConnectionCount - region.ConnectionCount)
            {
                throw new InvalidOperationException(
                    "Invalid connection range in MergedContoursMap.");
            }
        }

        private static void TraceContour(
        MergedContoursMap merged,
        TracedContoursMap traced,
        int startConnection,
        RegionMergedRange sourceRegion,
        int[] outgoingByVertex,
        byte[] visitedConnections,
        ref int contourWriteIndex,
        ref int vertexWriteIndex)
        {
            int firstVertex =
                sourceRegion.FirstVertex;

            int currentConnection = startConnection;

            int firstOutputVertex =
                traced.Regions.Length > 0
                    ? GetRegionVertexOffset(merged, traced, startConnection)
                    : 0;

            // Текущая позиция записи определяется по уже записанным
            // вершинам региона.
            int outputStart = firstOutputVertex + vertexWriteIndex;

            int contourVertexCount = 0;
            long twiceArea = 0;

            while (true)
            {
                if (visitedConnections[currentConnection] != 0)
                {
                    if (currentConnection == startConnection)
                        break;

                    throw new InvalidOperationException(
                        "Contour traversal entered an already visited connection.");
                }

                visitedConnections[currentConnection] = 1;

                ContourConnection connection =
                    merged.Connections[currentConnection];

                ContourVertex start =
                    merged.Vertices[connection.StartVertexIndex];

                ContourVertex end =
                    merged.Vertices[connection.EndVertexIndex];

                traced.Vertices[outputStart + contourVertexCount] =
                    new TracedContourVertex
                    {
                        Position = start.Position,
                        GridX = start.GridX,
                        GridZ = start.GridZ
                    };

                traced.Edges[outputStart + contourVertexCount] =
                    new TracedContourEdge
                    {
                        SourceSpanIndex = connection.SourceSpanIndex,
                        Side = connection.Side
                    };

                // Точная знаковая площадь в координатах сетки.
                twiceArea +=
                    (long)start.GridX * end.GridZ -
                    (long)end.GridX * start.GridZ;

                contourVertexCount++;

                currentConnection =
                    outgoingByVertex[connection.EndVertexIndex];

                if (currentConnection == startConnection)
                    break;

                if (contourVertexCount > sourceRegion.ConnectionCount)
                {
                    throw new InvalidOperationException(
                        "Contour traversal exceeded the region connection count.");
                }
            }

            if (contourVertexCount < 3)
            {
                throw new InvalidOperationException(
                    "A contour must contain at least three vertices.");
            }

            if (twiceArea == 0)
            {
                throw new InvalidOperationException(
                    "Contour has zero signed area.");
            }

            TracedContourType type =
                twiceArea > 0
                    ? TracedContourType.Outer
                    : TracedContourType.Hole;

            traced.Contours[contourWriteIndex++] =
                new TracedContourRange
                {
                    FirstVertex = outputStart,
                    VertexCount = contourVertexCount,
                    Type = type
                };

            vertexWriteIndex += contourVertexCount;
        }

        private static int GetRegionVertexOffset(
       MergedContoursMap merged,
       TracedContoursMap traced,
       int connectionIndex)
        {
            // Находим регион, которому принадлежит connectionIndex.
            // Используем диапазоны связей, поскольку диапазоны вершин
            // в TracedContoursMap могут иметь другие размеры.
            for (int i = 0; i < merged.RegionCount; i++)
            {
                RegionMergedRange region =
                    merged.Regions[i];

                int end =
                    region.FirstConnection + region.ConnectionCount;

                if (connectionIndex >= region.FirstConnection &&
                    connectionIndex < end)
                {
                    return traced.Regions[i].FirstContour == -1
                        ? 0
                        : GetRegionFirstVertex(traced, i);
                }
            }

            throw new InvalidOperationException(
                "Connection does not belong to any region.");
        }

        private static int GetRegionFirstVertex(
        TracedContoursMap traced,
        int regionIndex)
        {
            int offset = 0;

            for (int i = 0; i < regionIndex; i++)
            {
                TracedRegionRange region = traced.Regions[i];

                int endContour =
                    region.FirstContour + region.ContourCount;

                if (region.ContourCount > 0)
                {
                    offset = Math.Max(
                        offset,
                        traced.Contours[endContour - 1].FirstVertex +
                        traced.Contours[endContour - 1].VertexCount);
                }
            }

            return offset;
        }
    }
}
