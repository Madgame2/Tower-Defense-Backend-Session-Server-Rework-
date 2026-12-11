using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CompactHeightfieldGeneration.Models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Connectivity.models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Models.Meta;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Raw.Models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Regions.Models;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Raw
{
    internal static class RawMapBuilder
    {
        public static RawContoursMap BuildRawCountur(
ConnectedHeightfield field,
RegionSet regions)
        {
            int regionCount = regions.RegionCount;

            RegionRawRange[] regionRanges = null;
            RawContourVertex[] vertices = null;
            RawContourConnection[] connections = null;

            try
            {
                regionRanges =
                    ArrayPool<RegionRawRange>.Shared.Rent(
                        Math.Max(1, regionCount));

                Array.Clear(regionRanges, 0, regionCount);

                // Первый проход: подсчитываем рёбра.
                CountEdgesPerRegion(
                    field,
                    regions,
                    regionRanges);

                // Вычисляем смещения.
                CalculateOffsets(
                    regionRanges,
                    regionCount);

                // Считаем общий размер массивов.
                int totalVertexCount = 0;
                int totalConnectionCount = 0;

                if (regionCount > 0)
                {
                    var lastRange = regionRanges[regionCount - 1];

                    totalVertexCount =
                        lastRange.FirstVertex + lastRange.VertexCount;

                    totalConnectionCount =
                        lastRange.FirstConnection + lastRange.ConnectionCount;
                }

                // Выделяем память.
                vertices =
                    ArrayPool<RawContourVertex>.Shared.Rent(
                        Math.Max(1, totalVertexCount));

                connections =
                    ArrayPool<RawContourConnection>.Shared.Rent(
                        Math.Max(1, totalConnectionCount));

                // Второй проход: непосредственно создаём рёбра.
                BuildRawData(
                    field,
                    regions,
                    regionRanges,
                    vertices,
                    connections);

                var map = new RawContoursMap
                {
                    Regions = regionRanges,
                    Vertices = vertices,
                    Connections = connections,

                    RegionCount = regionCount,
                    VertexCount = totalVertexCount,
                    ConnectionCount = totalConnectionCount
                };

                // Передаём владение массивами карте.
                regionRanges = null;
                vertices = null;
                connections = null;

                return map;
            }
            catch
            {
                throw;
            }
            finally
            {
                if (regionRanges != null)
                    ArrayPool<RegionRawRange>.Shared.Return(regionRanges);

                if (vertices != null)
                    ArrayPool<RawContourVertex>.Shared.Return(vertices);

                if (connections != null)
                    ArrayPool<RawContourConnection>.Shared.Return(connections);
            }
        }

        private static void BuildRawData(
                ConnectedHeightfield field,
                RegionSet regions,
                RegionRawRange[] regionRanges,
                RawContourVertex[] vertices,
                RawContourConnection[] connections)
        {
            // Начальные позиции записи для каждого региона.
            // Временные курсоры можно будет оптимизировать позднее.
            int[] vertexCursors = new int[regions.RegionCount];
            int[] connectionCursors = new int[regions.RegionCount];

            for (int i = 0; i < regions.RegionCount; i++)
            {
                vertexCursors[i] = regionRanges[i].FirstVertex;
                connectionCursors[i] = regionRanges[i].FirstConnection;
            }

            for (int x = 0; x < field.Width; x++)
            {
                for (int z = 0; z < field.Depth; z++)
                {
                    // Индексация должна совпадать с Connectivity и RegionPartitioner.
                    int columnIndex = z * field.Width + x;

                    var column = field.Columns[columnIndex];

                    for (int i = 0; i < column.SpanCount; i++)
                    {
                        int spanIndex = column.FirstSpan + i;

                        // Получаем идентификатор региона.
                        int regionId = regions.SpanRegionIds[spanIndex];

                        // 0 означает, что Span не принадлежит региону.
                        if (regionId == 0)
                            continue;

                        // RegionId начинается с 1,
                        // индексы массивов начинаются с 0.
                        int regionIndex = regionId - 1;

                        if ((uint)regionIndex >= (uint)regions.RegionCount)
                        {
                            throw new InvalidOperationException(
                                $"Invalid RegionId {regionId} for RegionCount {regions.RegionCount}. " +
                                $"SpanIndex: {spanIndex}."
                            );
                        }

                        // XMinus
                        if (!HasNeighbourInSameRegion(
                                field, regions, spanIndex, regionId, x - 1, z))
                        {
                            CreateEdge(
                                field,
                                spanIndex,
                                regionIndex,
                                x,
                                z,
                                ContourSide.XMinus,
                                vertices,
                                connections,
                                vertexCursors,
                                connectionCursors);
                        }

                        // XPlus
                        if (!HasNeighbourInSameRegion(
                                field, regions, spanIndex, regionId, x + 1, z))
                        {
                            CreateEdge(
                                field,
                                spanIndex,
                                regionIndex,
                                x,
                                z,
                                ContourSide.XPlus,
                                vertices,
                                connections,
                                vertexCursors,
                                connectionCursors);
                        }

                        // ZPlus
                        if (!HasNeighbourInSameRegion(
                                field, regions, spanIndex, regionId, x, z + 1))
                        {
                            CreateEdge(
                                field,
                                spanIndex,
                                regionIndex,
                                x,
                                z,
                                ContourSide.ZPlus,
                                vertices,
                                connections,
                                vertexCursors,
                                connectionCursors);
                        }

                        // ZMinus
                        if (!HasNeighbourInSameRegion(
                                field, regions, spanIndex, regionId, x, z - 1))
                        {
                            CreateEdge(
                                field,
                                spanIndex,
                                regionIndex,
                                x,
                                z,
                                ContourSide.ZMinus,
                                vertices,
                                connections,
                                vertexCursors,
                                connectionCursors);
                        }
                    }
                }
            }
        }

        private static void CreateEdge(
            ConnectedHeightfield field,
            int spanIndex,
            int regionIndex,
            int x,
            int z,
            ContourSide side,
            RawContourVertex[] vertices,
            RawContourConnection[] connections,
            int[] vertexCursors,
            int[] connectionCursors)
        {
            int vertexIndex = vertexCursors[regionIndex];
            int connectionIndex = connectionCursors[regionIndex];

            GetEdgeVertices(
                field,
                spanIndex,
                x,
                z,
                side,
                out RawContourVertex start,
                out RawContourVertex end);

            vertices[vertexIndex] = start;
            vertices[vertexIndex + 1] = end;

            connections[connectionIndex] = new RawContourConnection
            {
                StartVertexIndex = vertexIndex,
                EndVertexIndex = vertexIndex + 1,
                SourceSpanIndex = spanIndex,
                Side = side
            };

            vertexCursors[regionIndex] += 2;
            connectionCursors[regionIndex]++;
        }

        private static void CountEdgesPerRegion(
    ConnectedHeightfield field,
    RegionSet regions,
    RegionRawRange[] regionRanges)
        {
            for (int x = 0; x < field.Width; x++)
            {
                for (int z = 0; z < field.Depth; z++)
                {
                    int columnIndex = z * field.Width + x;
                    var column = field.Columns[columnIndex];

                    for (int i = 0; i < column.SpanCount; i++)
                    {
                        int spanIndex = column.FirstSpan + i;
                        int regionId = regions.SpanRegionIds[spanIndex];

                        if (regionId == 0)
                            continue;

                        int regionIndex = regionId - 1;

                        if ((uint)regionIndex >= (uint)regions.RegionCount)
                        {
                            throw new InvalidOperationException(
                                $"Invalid RegionId {regionId} for RegionCount {regions.RegionCount}. " +
                                $"SpanIndex: {spanIndex}."
                            );
                        }

                        if (!HasNeighbourInSameRegion(
                                field, regions, spanIndex, regionId, x - 1, z))
                            AddEdge(regionRanges, regionIndex);

                        if (!HasNeighbourInSameRegion(
                                field, regions, spanIndex, regionId, x + 1, z))
                            AddEdge(regionRanges, regionIndex);

                        if (!HasNeighbourInSameRegion(
                                field, regions, spanIndex, regionId, x, z - 1))
                            AddEdge(regionRanges, regionIndex);

                        if (!HasNeighbourInSameRegion(
                                field, regions, spanIndex, regionId, x, z + 1))
                            AddEdge(regionRanges, regionIndex);
                    }
                }
            }
        }

        private static void GetEdgeVertices(
    ConnectedHeightfield field,
    int spanIndex,
    int x,
    int z,
    ContourSide side,
    out RawContourVertex start,
    out RawContourVertex end)
        {
            if ((uint)spanIndex >= (uint)field.SpanCount)
            {
                throw new InvalidOperationException(
                    $"Invalid SpanIndex in RawMapBuilder. " +
                    $"SpanIndex: {spanIndex}, " +
                    $"SpanCount: {field.SpanCount}, " +
                    $"Spans.Length: {field.Spans.Length}, " +
                    $"Cell: ({x}, {z}), " +
                    $"Side: {side}"
                );
            }

            ref readonly ConnectedHeightfieldSpan span =
                ref field.Spans[spanIndex];

            int startX;
            int startZ;
            int endX;
            int endZ;

            switch (side)
            {
                case ContourSide.XMinus:
                    // UL -> LL
                    startX = x;
                    startZ = z + 1;
                    endX = x;
                    endZ = z;
                    break;

                case ContourSide.XPlus:
                    // LR -> UR
                    startX = x + 1;
                    startZ = z;
                    endX = x + 1;
                    endZ = z + 1;
                    break;

                case ContourSide.ZMinus:
                    // LL -> LR
                    startX = x;
                    startZ = z;
                    endX = x + 1;
                    endZ = z;
                    break;

                case ContourSide.ZPlus:
                    // UR -> UL
                    startX = x + 1;
                    startZ = z + 1;
                    endX = x;
                    endZ = z + 1;
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(side));
            }

            Vector3 normal = span.SurfaceNormal;

            float planeX = field.Origin.X + (x + 0.5f) * field.CellSize;
            float planeZ = field.Origin.Z + (z + 0.5f) * field.CellSize;
            float planeY = field.Origin.Y + span.FloorHeight * field.CellHeight;

            float startWorldX =
                field.Origin.X + startX * field.CellSize;

            float startWorldZ =
                field.Origin.Z + startZ * field.CellSize;

            float endWorldX =
                field.Origin.X + endX * field.CellSize;

            float endWorldZ =
                field.Origin.Z + endZ * field.CellSize;

            float startWorldY = CalculatePlaneHeight(
                planeX, planeY, planeZ,
                normal, startWorldX, startWorldZ);

            float endWorldY = CalculatePlaneHeight(
                planeX, planeY, planeZ,
                normal, endWorldX, endWorldZ);

            start = new RawContourVertex
            {
                Position = new Vector3(
                    startWorldX, startWorldY, startWorldZ),
                GridX = startX,
                GridZ = startZ
            };

            end = new RawContourVertex
            {
                Position = new Vector3(
                    endWorldX, endWorldY, endWorldZ),
                GridX = endX,
                GridZ = endZ
            };
        }

        private static float CalculatePlaneHeight(
            float planeX,
            float planeY,
            float planeZ,
            Vector3 normal,
            float worldX,
            float worldZ)
        {
            return planeY -
                (normal.X * (worldX - planeX) +
                 normal.Z * (worldZ - planeZ)) / normal.Y;
        }

        private static void CalculateOffsets(
    RegionRawRange[] ranges,
    int regionCount)
        {
            int vertexOffset = 0;
            int connectionOffset = 0;

            for (int i = 0; i < regionCount; i++)
            {
                ranges[i].FirstVertex = vertexOffset;
                ranges[i].FirstConnection = connectionOffset;

                vertexOffset += ranges[i].VertexCount;
                connectionOffset += ranges[i].ConnectionCount;
            }
        }

        private static void AddEdge(
            RegionRawRange[] ranges,
            int regionId)
        {
            ranges[regionId].VertexCount += 2;
            ranges[regionId].ConnectionCount++;
        }

        private static bool HasNeighbourInSameRegion(
                ConnectedHeightfield field,
                RegionSet regions,
                int currentSpanIndex,
                int regionId,
                int neighbourX,
                int neighbourZ)
        {
            // Проверяем границы Heightfield.
            if (neighbourX < 0 ||
                neighbourX >= field.Width ||
                neighbourZ < 0 ||
                neighbourZ >= field.Depth)
            {
                return false;
            }

            int columnIndex =
                neighbourZ * field.Width + neighbourX;

            var neighbourColumn =
                field.Columns[columnIndex];

            return HasLinkedNeighbourInRegion(
                field,
                regions,
                currentSpanIndex,
                neighbourColumn,
                regionId);
        }

        private static bool HasLinkedNeighbourInRegion(
            ConnectedHeightfield field,
            RegionSet regions,
            int currentSpanIndex,
            CompactHeightfieldColumn neighbourColumn,
            int regionId)
        {
            int start = field.ConnectionOffsets[currentSpanIndex];
            int end = field.ConnectionOffsets[currentSpanIndex + 1];

            int columnStart = neighbourColumn.FirstSpan;
            int columnEnd = columnStart + neighbourColumn.SpanCount;

            for (int i = start; i < end; i++)
            {
                int targetSpanIndex =
                    field.Connections[i].TargetSpanIndex;

                // Проверяем, принадлежит ли сосед
                // нужной колонке.
                if (targetSpanIndex < columnStart ||
                    targetSpanIndex >= columnEnd)
                {
                    continue;
                }

                // Проверяем принадлежность той же области.
                if (regions.SpanRegionIds[targetSpanIndex] == regionId)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
