using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CompactHeightfieldGeneration.Models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Connectivity.models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Merge.Models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Models.Meta;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Raw.Models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Regions.Models;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Merge
{
    internal static class ContourMerger
    {
        private const int SideCount = 4;

        public static MergedContoursMap Build(
            ConnectedHeightfield field,
            RegionSet regions,
            RawContoursMap raw)
        {
            int regionCount = raw.RegionCount;

            int[] edgeBySpanSide = null;
            int[] vertexParents = null;
            int[] vertexRemap = null;
            int[] mergedVertexCounts = null;

            MergedContoursMap mergedMap = null;

            try
            {
                // Временная таблица:
                // SpanIndex * 4 + SideIndex -> RawConnectionIndex.
                int edgeLookupLength = checked(field.SpanCount * SideCount);

                edgeBySpanSide =
                    ArrayPool<int>.Shared.Rent(
                        Math.Max(1, edgeLookupLength));

                Array.Fill(
                    edgeBySpanSide,
                    -1,
                    0,
                    edgeLookupLength);

                // Каждая Raw-вершина изначально является самостоятельной.
                vertexParents =
                    ArrayPool<int>.Shared.Rent(
                        Math.Max(1, raw.VertexCount));

                for (int i = 0; i < raw.VertexCount; i++)
                    vertexParents[i] = i;

                // Заполняем таблицу исходных рёбер.
                BuildEdgeLookup(
                    field,
                    raw,
                    edgeBySpanSide);

                // Объединяем вершины рёбер одного Span.
                MergeVerticesWithinSpans(
                    field,
                    raw,
                    edgeBySpanSide,
                    vertexParents);

                // Объединяем вершины соседних связанных Span.
                MergeVerticesAcrossSpans(
                    field,
                    regions,
                    raw,
                    edgeBySpanSide,
                    vertexParents);

                MergeVerticesAtConcaveCorners(
                    field,
                    regions,
                    raw,
                    edgeBySpanSide,
                    vertexParents);

                // Считаем количество уникальных вершин по регионам.
                mergedVertexCounts =
                    ArrayPool<int>.Shared.Rent(
                        Math.Max(1, regionCount));

                Array.Clear(
                    mergedVertexCounts,
                    0,
                    regionCount);

                CountMergedVertices(
                    raw,
                    vertexParents,
                    mergedVertexCounts);

                // Выделяем итоговую структуру.
                mergedMap = AllocateMergedMap(
                    raw,
                    mergedVertexCounts);

                // Таблица соответствия старых и новых индексов.
                vertexRemap =
                    ArrayPool<int>.Shared.Rent(
                        Math.Max(1, raw.VertexCount));

                Array.Fill(
                    vertexRemap,
                    -1,
                    0,
                    raw.VertexCount);

                // Переносим уникальные вершины.
                BuildMergedVertices(
                    raw,
                    vertexParents,
                    vertexRemap,
                    mergedMap);

                // Переписываем связи, используя новые индексы.
                BuildMergedConnections(
                    raw,
                    vertexRemap,
                    mergedMap);

                MergedContoursMap result = mergedMap;
                mergedMap = null;

                return result;
            }
            catch
            {
                mergedMap?.Dispose();
                throw;
            }
            finally
            {
                if (edgeBySpanSide != null)
                    ArrayPool<int>.Shared.Return(edgeBySpanSide);

                if (vertexParents != null)
                    ArrayPool<int>.Shared.Return(vertexParents);

                if (vertexRemap != null)
                    ArrayPool<int>.Shared.Return(vertexRemap);

                if (mergedVertexCounts != null)
                    ArrayPool<int>.Shared.Return(mergedVertexCounts);
            }
        }

        private static void MergeVerticesAtConcaveCorners(
            ConnectedHeightfield field,
            RegionSet regions,
            RawContoursMap raw,
            int[] edgeBySpanSide,
            int[] vertexParents)
        {
            // Рассматриваем внутренние вершины сетки,
            // вокруг которых существуют четыре ячейки.
            for (int cornerX = 1; cornerX < field.Width; cornerX++)
            {
                for (int cornerZ = 1; cornerZ < field.Depth; cornerZ++)
                {
                    // Диагональная пара NW - SE.
                    // Возможные промежуточные ячейки: SW и NE.

                    MergeDiagonalCornerPair(
                        field,
                        regions,
                        raw,
                        edgeBySpanSide,
                        vertexParents,
                        cornerX,
                        cornerZ,
                        cornerX - 1, cornerZ,
                        cornerX, cornerZ - 1,
                        cornerX - 1, cornerZ - 1,
                        cornerX, cornerZ);

                    // Диагональная пара NE - SW.
                    // Возможные промежуточные ячейки: NW и SE.

                    MergeDiagonalCornerPair(
                        field,
                        regions,
                        raw,
                        edgeBySpanSide,
                        vertexParents,
                        cornerX,
                        cornerZ,
                        cornerX, cornerZ,
                        cornerX - 1, cornerZ - 1,
                        cornerX - 1, cornerZ,
                        cornerX, cornerZ - 1);
                }
            }
        }

        private static void MergeDiagonalCornerPair(
            ConnectedHeightfield field,
            RegionSet regions,
            RawContoursMap raw,
            int[] edgeBySpanSide,
            int[] vertexParents,
            int cornerX,
            int cornerZ,
            int firstX,
            int firstZ,
            int secondX,
            int secondZ,
            int bridgeAX,
            int bridgeAZ,
            int bridgeBX,
            int bridgeBZ)
        {
            int firstColumnIndex =
                GetColumnIndex(field, firstX, firstZ);

            int secondColumnIndex =
                GetColumnIndex(field, secondX, secondZ);

            CompactHeightfieldColumn firstColumn =
                field.Columns[firstColumnIndex];

            CompactHeightfieldColumn secondColumn =
                field.Columns[secondColumnIndex];

            for (int i = 0; i < firstColumn.SpanCount; i++)
            {
                int firstSpanIndex =
                    firstColumn.FirstSpan + i;

                int regionId =
                    regions.SpanRegionIds[firstSpanIndex];

                if (regionId <= 0)
                    continue;

                if (!TryGetVertexAtCorner(
                        raw,
                        edgeBySpanSide,
                        firstSpanIndex,
                        firstX,
                        firstZ,
                        cornerX,
                        cornerZ,
                        out int firstVertex))
                {
                    continue;
                }

                for (int j = 0; j < secondColumn.SpanCount; j++)
                {
                    int secondSpanIndex =
                        secondColumn.FirstSpan + j;

                    if (regions.SpanRegionIds[secondSpanIndex] != regionId)
                        continue;

                    if (!TryGetVertexAtCorner(
                            raw,
                            edgeBySpanSide,
                            secondSpanIndex,
                            secondX,
                            secondZ,
                            cornerX,
                            cornerZ,
                            out int secondVertex))
                    {
                        continue;
                    }

                    // Проверяем оба возможных промежуточных участка.
                    bool bridgeA = HasCommonBridge(
                        field,
                        regions,
                        regionId,
                        firstSpanIndex,
                        secondSpanIndex,
                        bridgeAX,
                        bridgeAZ);

                    bool bridgeB = HasCommonBridge(
                        field,
                        regions,
                        regionId,
                        firstSpanIndex,
                        secondSpanIndex,
                        bridgeBX,
                        bridgeBZ);

                    // Нужен ровно один общий физически доступный
                    // промежуточный участок.
                    //
                    // Ни одного — диагональное соприкосновение.
                    // Оба — нет однозначного вогнутого угла.
                    if (bridgeA == bridgeB)
                        continue;

                    Union(
                        vertexParents,
                        firstVertex,
                        secondVertex);
                }
            }
        }

        private static bool HasCommonBridge(
            ConnectedHeightfield field,
            RegionSet regions,
            int regionId,
            int firstSpanIndex,
            int secondSpanIndex,
            int bridgeX,
            int bridgeZ)
        {
            int columnIndex =
                GetColumnIndex(field, bridgeX, bridgeZ);

            CompactHeightfieldColumn column =
                field.Columns[columnIndex];

            for (int i = 0; i < column.SpanCount; i++)
            {
                int bridgeSpanIndex =
                    column.FirstSpan + i;

                if (regions.SpanRegionIds[bridgeSpanIndex] != regionId)
                    continue;

                if (!HasPhysicalConnection(
                        field,
                        firstSpanIndex,
                        bridgeSpanIndex))
                {
                    continue;
                }

                if (!HasPhysicalConnection(
                        field,
                        secondSpanIndex,
                        bridgeSpanIndex))
                {
                    continue;
                }

                return true;
            }

            return false;
        }

        private static bool HasPhysicalConnection(
            ConnectedHeightfield field,
            int firstSpanIndex,
            int secondSpanIndex)
        {
            return HasDirectedConnection(
                       field,
                       firstSpanIndex,
                       secondSpanIndex) ||
                   HasDirectedConnection(
                       field,
                       secondSpanIndex,
                       firstSpanIndex);
        }

        private static bool HasDirectedConnection(
            ConnectedHeightfield field,
            int sourceSpanIndex,
            int targetSpanIndex)
        {
            int start =
                field.ConnectionOffsets[sourceSpanIndex];

            int end =
                field.ConnectionOffsets[sourceSpanIndex + 1];

            for (int i = start; i < end; i++)
            {
                if (field.Connections[i].TargetSpanIndex == targetSpanIndex)
                    return true;
            }

            return false;
        }

        private static void BuildEdgeLookup(
            ConnectedHeightfield field,
            RawContoursMap raw,
            int[] edgeBySpanSide)
        {
            for (int i = 0; i < raw.ConnectionCount; i++)
            {
                RawContourConnection connection = raw.Connections[i];

                if ((uint)connection.SourceSpanIndex >= (uint)field.SpanCount)
                    throw new InvalidOperationException(
                        "Raw connection contains an invalid SourceSpanIndex.");

                int sideIndex = GetSideIndex(connection.Side);

                int lookupIndex =
                    connection.SourceSpanIndex * SideCount + sideIndex;

                if (edgeBySpanSide[lookupIndex] != -1)
                    throw new InvalidOperationException(
                        "Multiple raw connections exist for the same Span side.");

                edgeBySpanSide[lookupIndex] = i;
            }
        }

        private static int GetSideIndex(ContourSide side)
        {
            return side switch
            {
                ContourSide.XMinus => 0,
                ContourSide.XPlus => 1,
                ContourSide.ZMinus => 2,
                ContourSide.ZPlus => 3,

                _ => throw new ArgumentOutOfRangeException(nameof(side))
            };
        }

        private static void MergeVerticesWithinSpans(
            ConnectedHeightfield field,
            RawContoursMap raw,
            int[] edgeBySpanSide,
            int[] vertexParents)
        {
            for (int x = 0; x < field.Width; x++)
            {
                for (int z = 0; z < field.Depth; z++)
                {
                    int columnIndex = GetColumnIndex(field, x, z);
                    CompactHeightfieldColumn column =
                        field.Columns[columnIndex];

                    for (int i = 0; i < column.SpanCount; i++)
                    {
                        int spanIndex = column.FirstSpan + i;

                        // Нижний левый угол (LL).
                        MergeCornerPair(
                            raw, edgeBySpanSide, vertexParents,
                            spanIndex,
                            ContourSide.XMinus, true,
                            ContourSide.ZMinus, false);

                        // Верхний левый угол (UL).
                        MergeCornerPair(
                            raw, edgeBySpanSide, vertexParents,
                            spanIndex,
                            ContourSide.XMinus, false,
                            ContourSide.ZPlus, true);

                        // Нижний правый угол (LR).
                        MergeCornerPair(
                            raw, edgeBySpanSide, vertexParents,
                            spanIndex,
                            ContourSide.XPlus, false,
                            ContourSide.ZMinus, true);

                        // Верхний правый угол (UR).
                        MergeCornerPair(
                            raw, edgeBySpanSide, vertexParents,
                            spanIndex,
                            ContourSide.XPlus, true,
                            ContourSide.ZPlus, false);
                    }
                }
            }
        }

        private static void MergeCornerPair(
            RawContoursMap raw,
            int[] edgeBySpanSide,
            int[] vertexParents,
            int spanIndex,
            ContourSide firstSide,
            bool firstEnd,
            ContourSide secondSide,
            bool secondEnd)
        {
            if (!TryGetVertexOnSide(
                    raw,
                    edgeBySpanSide,
                    spanIndex,
                    firstSide,
                    firstEnd,
                    out int firstVertex))
                return;

            if (!TryGetVertexOnSide(
                    raw,
                    edgeBySpanSide,
                    spanIndex,
                    secondSide,
                    secondEnd,
                    out int secondVertex))
                return;

            Union(
                vertexParents,
                firstVertex,
                secondVertex);
        }

        private static void MergeVerticesAcrossSpans(
            ConnectedHeightfield field,
            RegionSet regions,
            RawContoursMap raw,
            int[] edgeBySpanSide,
            int[] vertexParents)
        {
            for (int x = 0; x < field.Width; x++)
            {
                for (int z = 0; z < field.Depth; z++)
                {
                    int columnIndex = GetColumnIndex(field, x, z);
                    CompactHeightfieldColumn column =
                        field.Columns[columnIndex];

                    for (int i = 0; i < column.SpanCount; i++)
                    {
                        int currentSpanIndex = column.FirstSpan + i;

                        int currentRegion =
                            regions.SpanRegionIds[currentSpanIndex];

                        if (currentRegion <= 0)
                            continue;

                        int connectionStart =
                            field.ConnectionOffsets[currentSpanIndex];

                        int connectionEnd =
                            field.ConnectionOffsets[currentSpanIndex + 1];

                        for (int j = connectionStart; j < connectionEnd; j++)
                        {
                            int neighbourSpanIndex =
                                field.Connections[j].TargetSpanIndex;

                            if (neighbourSpanIndex == currentSpanIndex)
                                continue;

                            int neighbourRegion =
                                regions.SpanRegionIds[neighbourSpanIndex];

                            if (neighbourRegion != currentRegion)
                                continue;

                            // Находим колонку соседнего Span и сторону связи.
                            if (!TryGetNeighbourPosition(
                                    field,
                                    x,
                                    z,
                                    neighbourSpanIndex,
                                    out int neighbourX,
                                    out int neighbourZ,
                                    out ContourSide side))
                                continue;

                            // Получаем два угла общей стороны.
                            GetSharedSideCorners(
                                x,
                                z,
                                side,
                                out int corner1X,
                                out int corner1Z,
                                out int corner2X,
                                out int corner2Z);

                            // Чтобы результат не зависел от направления
                            // обхода CSR-связи, первым выбираем Span
                            // с меньшим индексом.
                            bool currentIsFirst =
                                currentSpanIndex < neighbourSpanIndex;

                            int firstSpanIndex =
                                currentIsFirst
                                    ? currentSpanIndex
                                    : neighbourSpanIndex;

                            int firstX =
                                currentIsFirst ? x : neighbourX;

                            int firstZ =
                                currentIsFirst ? z : neighbourZ;

                            int secondSpanIndex =
                                currentIsFirst
                                    ? neighbourSpanIndex
                                    : currentSpanIndex;

                            int secondX =
                                currentIsFirst ? neighbourX : x;

                            int secondZ =
                                currentIsFirst ? neighbourZ : z;

                            // Объединяем первую общую вершину.
                            MergeSharedCorner(
                                raw,
                                edgeBySpanSide,
                                vertexParents,
                                firstSpanIndex,
                                firstX,
                                firstZ,
                                secondSpanIndex,
                                secondX,
                                secondZ,
                                corner1X,
                                corner1Z);

                            // Объединяем вторую общую вершину.
                            MergeSharedCorner(
                                raw,
                                edgeBySpanSide,
                                vertexParents,
                                firstSpanIndex,
                                firstX,
                                firstZ,
                                secondSpanIndex,
                                secondX,
                                secondZ,
                                corner2X,
                                corner2Z);
                        }
                    }
                }
            }
        }

        private static void MergeSharedCorner(
            RawContoursMap raw,
            int[] edgeBySpanSide,
            int[] vertexParents,
            int firstSpanIndex,
            int firstX,
            int firstZ,
            int secondSpanIndex,
            int secondX,
            int secondZ,
            int cornerX,
            int cornerZ)
        {
            if (!TryGetVertexAtCorner(
                    raw,
                    edgeBySpanSide,
                    firstSpanIndex,
                    firstX,
                    firstZ,
                    cornerX,
                    cornerZ,
                    out int firstVertex))
                return;

            if (!TryGetVertexAtCorner(
                    raw,
                    edgeBySpanSide,
                    secondSpanIndex,
                    secondX,
                    secondZ,
                    cornerX,
                    cornerZ,
                    out int secondVertex))
                return;

            Union(
                vertexParents,
                firstVertex,
                secondVertex);
        }

        private static bool TryGetNeighbourPosition(
            ConnectedHeightfield field,
            int x,
            int z,
            int neighbourSpanIndex,
            out int neighbourX,
            out int neighbourZ,
            out ContourSide side)
        {
            // XMinus.
            if (x > 0 &&
                IsSpanInColumn(
                    field,
                    x - 1,
                    z,
                    neighbourSpanIndex))
            {
                neighbourX = x - 1;
                neighbourZ = z;
                side = ContourSide.XMinus;
                return true;
            }

            // XPlus.
            if (x + 1 < field.Width &&
                IsSpanInColumn(
                    field,
                    x + 1,
                    z,
                    neighbourSpanIndex))
            {
                neighbourX = x + 1;
                neighbourZ = z;
                side = ContourSide.XPlus;
                return true;
            }

            // ZMinus.
            if (z > 0 &&
                IsSpanInColumn(
                    field,
                    x,
                    z - 1,
                    neighbourSpanIndex))
            {
                neighbourX = x;
                neighbourZ = z - 1;
                side = ContourSide.ZMinus;
                return true;
            }

            // ZPlus.
            if (z + 1 < field.Depth &&
                IsSpanInColumn(
                    field,
                    x,
                    z + 1,
                    neighbourSpanIndex))
            {
                neighbourX = x;
                neighbourZ = z + 1;
                side = ContourSide.ZPlus;
                return true;
            }

            neighbourX = 0;
            neighbourZ = 0;
            side = default;
            return false;
        }

        private static bool IsSpanInColumn(
            ConnectedHeightfield field,
            int x,
            int z,
            int spanIndex)
        {
            int columnIndex = GetColumnIndex(field, x, z);
            CompactHeightfieldColumn column =
                field.Columns[columnIndex];

            int end = column.FirstSpan + column.SpanCount;

            return spanIndex >= column.FirstSpan &&
                   spanIndex < end;
        }

        private static void GetSharedSideCorners(
            int x,
            int z,
            ContourSide side,
            out int corner1X,
            out int corner1Z,
            out int corner2X,
            out int corner2Z)
        {
            switch (side)
            {
                case ContourSide.XMinus:
                    corner1X = x;
                    corner1Z = z;

                    corner2X = x;
                    corner2Z = z + 1;
                    break;

                case ContourSide.XPlus:
                    corner1X = x + 1;
                    corner1Z = z;

                    corner2X = x + 1;
                    corner2Z = z + 1;
                    break;

                case ContourSide.ZMinus:
                    corner1X = x;
                    corner1Z = z;

                    corner2X = x + 1;
                    corner2Z = z;
                    break;

                case ContourSide.ZPlus:
                    corner1X = x;
                    corner1Z = z + 1;

                    corner2X = x + 1;
                    corner2Z = z + 1;
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(side));
            }
        }

        private static bool TryGetVertexAtCorner(
            RawContoursMap raw,
            int[] edgeBySpanSide,
            int spanIndex,
            int x,
            int z,
            int cornerX,
            int cornerZ,
            out int vertexIndex)
        {
            // Нижний левый угол (LL).
            if (cornerX == x && cornerZ == z)
            {
                if (TryGetVertexOnSide(
                        raw, edgeBySpanSide,
                        spanIndex, ContourSide.XMinus, true,
                        out vertexIndex))
                    return true;

                return TryGetVertexOnSide(
                    raw, edgeBySpanSide,
                    spanIndex, ContourSide.ZMinus, false,
                    out vertexIndex);
            }

            // Верхний левый угол (UL).
            if (cornerX == x && cornerZ == z + 1)
            {
                if (TryGetVertexOnSide(
                        raw, edgeBySpanSide,
                        spanIndex, ContourSide.XMinus, false,
                        out vertexIndex))
                    return true;

                return TryGetVertexOnSide(
                    raw, edgeBySpanSide,
                    spanIndex, ContourSide.ZPlus, true,
                    out vertexIndex);
            }

            // Нижний правый угол (LR).
            if (cornerX == x + 1 && cornerZ == z)
            {
                if (TryGetVertexOnSide(
                        raw, edgeBySpanSide,
                        spanIndex, ContourSide.XPlus, false,
                        out vertexIndex))
                    return true;

                return TryGetVertexOnSide(
                    raw, edgeBySpanSide,
                    spanIndex, ContourSide.ZMinus, true,
                    out vertexIndex);
            }

            // Верхний правый угол (UR).
            if (cornerX == x + 1 && cornerZ == z + 1)
            {
                if (TryGetVertexOnSide(
                        raw, edgeBySpanSide,
                        spanIndex, ContourSide.XPlus, true,
                        out vertexIndex))
                    return true;

                return TryGetVertexOnSide(
                    raw, edgeBySpanSide,
                    spanIndex, ContourSide.ZPlus, false,
                    out vertexIndex);
            }

            vertexIndex = -1;
            return false;
        }

        private static bool TryGetVertexOnSide(
            RawContoursMap raw,
            int[] edgeBySpanSide,
            int spanIndex,
            ContourSide side,
            bool end,
            out int vertexIndex)
        {
            int lookupIndex =
                spanIndex * SideCount + GetSideIndex(side);

            int connectionIndex = edgeBySpanSide[lookupIndex];

            if (connectionIndex == -1)
            {
                vertexIndex = -1;
                return false;
            }

            RawContourConnection connection =
                raw.Connections[connectionIndex];

            vertexIndex = end
                ? connection.EndVertexIndex
                : connection.StartVertexIndex;

            return true;
        }

        private static void Union(
            int[] parents,
            int firstVertex,
            int secondVertex)
        {
            int firstRoot = FindRoot(parents, firstVertex);
            int secondRoot = FindRoot(parents, secondVertex);

            if (firstRoot == secondRoot)
                return;

            // Сохраняем представителем вершину первого Span.
            parents[secondRoot] = firstRoot;
        }

        private static int FindRoot(
            int[] parents,
            int vertexIndex)
        {
            int root = vertexIndex;

            while (parents[root] != root)
                root = parents[root];

            // Сжатие пути.
            while (parents[vertexIndex] != vertexIndex)
            {
                int next = parents[vertexIndex];

                parents[vertexIndex] = root;
                vertexIndex = next;
            }

            return root;
        }

        private static void CountMergedVertices(
            RawContoursMap raw,
            int[] vertexParents,
            int[] mergedVertexCounts)
        {
            for (int regionId = 0;
                 regionId < raw.RegionCount;
                 regionId++)
            {
                RegionRawRange range = raw.Regions[regionId];

                int end = range.FirstVertex + range.VertexCount;

                for (int i = range.FirstVertex; i < end; i++)
                {
                    if (FindRoot(vertexParents, i) == i)
                        mergedVertexCounts[regionId]++;
                }
            }
        }

        private static MergedContoursMap AllocateMergedMap(
            RawContoursMap raw,
            int[] mergedVertexCounts)
        {
            int regionCount = raw.RegionCount;

            RegionMergedRange[] regionRanges = null;
            ContourVertex[] vertices = null;
            ContourConnection[] connections = null;

            try
            {
                int totalVertexCount = 0;
                int totalConnectionCount = 0;

                for (int i = 0; i < regionCount; i++)
                {
                    totalVertexCount += mergedVertexCounts[i];
                    totalConnectionCount += raw.Regions[i].ConnectionCount;
                }

                regionRanges =
                    ArrayPool<RegionMergedRange>.Shared.Rent(
                        Math.Max(1, regionCount));

                vertices =
                    ArrayPool<ContourVertex>.Shared.Rent(
                        Math.Max(1, totalVertexCount));

                connections =
                    ArrayPool<ContourConnection>.Shared.Rent(
                        Math.Max(1, totalConnectionCount));

                int vertexOffset = 0;
                int connectionOffset = 0;

                for (int i = 0; i < regionCount; i++)
                {
                    regionRanges[i] = new RegionMergedRange
                    {
                        FirstVertex = vertexOffset,
                        VertexCount = mergedVertexCounts[i],

                        FirstConnection = connectionOffset,
                        ConnectionCount = raw.Regions[i].ConnectionCount
                    };

                    vertexOffset += mergedVertexCounts[i];
                    connectionOffset += raw.Regions[i].ConnectionCount;
                }

                var map = new MergedContoursMap
                {
                    Regions = regionRanges,
                    Vertices = vertices,
                    Connections = connections,

                    RegionCount = regionCount,
                    VertexCount = totalVertexCount,
                    ConnectionCount = totalConnectionCount
                };

                regionRanges = null;
                vertices = null;
                connections = null;

                return map;
            }
            finally
            {
                if (regionRanges != null)
                    ArrayPool<RegionMergedRange>.Shared.Return(regionRanges);

                if (vertices != null)
                    ArrayPool<ContourVertex>.Shared.Return(vertices);

                if (connections != null)
                    ArrayPool<ContourConnection>.Shared.Return(connections);
            }
        }

        private static void BuildMergedVertices(
            RawContoursMap raw,
            int[] vertexParents,
            int[] vertexRemap,
            MergedContoursMap mergedMap)
        {
            for (int regionId = 0;
                 regionId < raw.RegionCount;
                 regionId++)
            {
                RegionRawRange rawRange = raw.Regions[regionId];
                RegionMergedRange mergedRange = mergedMap.Regions[regionId];

                int rawEnd =
                    rawRange.FirstVertex + rawRange.VertexCount;

                int writeIndex = mergedRange.FirstVertex;

                // Сначала записываем только корневые вершины.
                for (int i = rawRange.FirstVertex; i < rawEnd; i++)
                {
                    int root = FindRoot(vertexParents, i);

                    if (root != i)
                        continue;

                    RawContourVertex rawVertex = raw.Vertices[root];

                    mergedMap.Vertices[writeIndex] = new ContourVertex
                    {
                        Position = rawVertex.Position,

                        GridX = rawVertex.GridX,
                        GridZ = rawVertex.GridZ
                    };

                    vertexRemap[root] = writeIndex;
                    writeIndex++;
                }

                if (writeIndex !=
                    mergedRange.FirstVertex + mergedRange.VertexCount)
                {
                    throw new InvalidOperationException(
                        "Merged vertex count does not match the allocated range.");
                }

                // Теперь каждому исходному индексу назначаем
                // индекс его объединённой вершины.
                for (int i = rawRange.FirstVertex; i < rawEnd; i++)
                {
                    int root = FindRoot(vertexParents, i);

                    vertexRemap[i] = vertexRemap[root];
                }
            }
        }

        private static int GetColumnIndex(
    ConnectedHeightfield field,
    int x,
    int z)
        {
            return z * field.Width + x;
        }
        private static void BuildMergedConnections(
            RawContoursMap raw,
            int[] vertexRemap,
            MergedContoursMap mergedMap)
        {
            for (int regionId = 0;
                 regionId < raw.RegionCount;
                 regionId++)
            {
                RegionRawRange rawRange = raw.Regions[regionId];
                RegionMergedRange mergedRange = mergedMap.Regions[regionId];

                for (int i = 0; i < rawRange.ConnectionCount; i++)
                {
                    RawContourConnection rawConnection =
                        raw.Connections[rawRange.FirstConnection + i];

                    int startVertex =
                        vertexRemap[rawConnection.StartVertexIndex];

                    int endVertex =
                        vertexRemap[rawConnection.EndVertexIndex];

                    if (startVertex == -1 || endVertex == -1)
                        throw new InvalidOperationException(
                            "Raw connection references an unmapped vertex.");

                    mergedMap.Connections[
                        mergedRange.FirstConnection + i] = new ContourConnection
                        {
                            StartVertexIndex = startVertex,
                            EndVertexIndex = endVertex,

                            SourceSpanIndex = rawConnection.SourceSpanIndex,
                            Side = rawConnection.Side
                        };
                }
            }
        }
    }
}
