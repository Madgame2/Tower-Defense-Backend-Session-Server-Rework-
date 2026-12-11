using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Connectivity.Meta;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Connectivity.models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Approximation.Args;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Approximation.Models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Approximation.RDP;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Models.Meta;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Tracer.Meta;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Tracer.Models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Regions.Models;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Approximation
{
    internal static class BoundaryExtractor
    {
        public static ContourBoundaryMap Build(
            ConnectedHeightfield field,
            RegionSet regions,
            TracedContoursMap traced)
        {
            return Build(
                field,
                regions,
                traced,
                BoundaryExtractionSettings.Default);
        }

        public static ContourBoundaryMap Build(
           ConnectedHeightfield field,
           RegionSet regions,
           TracedContoursMap traced,
           BoundaryExtractionSettings settings)
        {
            ValidateInput(field, regions, traced, settings);

            List<BoundarySegmentPlan> segments = new();

            List<BoundaryContourPlan> contours =
                new(traced.ContourCount);

            List<ContourBoundaryRegionRange> regionRanges =
                new(traced.RegionCount);

            // Каждое физическое ребро может принадлежать
            // только одной уникальной общей границе.
            //
            // Value = индекс BoundarySegmentPlan.

            Dictionary<BoundaryEdgeKey, int> edgeToSegment = new();

            // -------------------------------------------------
            // 1. Строим план обработки всех контуров.
            // -------------------------------------------------

            for (int regionIndex = 0;
                 regionIndex < traced.RegionCount;
                 regionIndex++)
            {
                TracedRegionRange region =
                    traced.Regions[regionIndex];

                int firstContour = contours.Count;

                int regionId = regionIndex;
                bool regionIdResolved = false;

                for (int i = 0; i < region.ContourCount; i++)
                {
                    int contourIndex = region.FirstContour + i;

                    TracedContourRange contour =
                        traced.Contours[contourIndex];

                    int contourRegionId = ResolveContourRegionId(
                        regions,
                        traced,
                        contour,
                        regionIndex);

                    if (!regionIdResolved)
                    {
                        regionId = contourRegionId;
                        regionIdResolved = true;
                    }
                    else if (regionId != contourRegionId)
                    {
                        throw new InvalidOperationException(
                            $"Contours inside region range {regionIndex} " +
                            "belong to different regions.");
                    }

                    BoundaryContourPlan plan = ProcessContour(
                        field,
                        regions,
                        traced,
                        contour,
                        contourIndex,
                        contourRegionId,
                        segments,
                        edgeToSegment);

                    contours.Add(plan);
                }

                regionRanges.Add(
                    new ContourBoundaryRegionRange
                    {
                        RegionId = regionId,

                        FirstContour = firstContour,
                        ContourCount = contours.Count - firstContour
                    });
            }

            // -------------------------------------------------
            // 2. Аппроксимируем каждый уникальный сегмент.
            // -------------------------------------------------

            SimplifySegments(
                segments,
                field.CellSize,
                settings);

            // -------------------------------------------------
            // 3. Восстанавливаем исходную последовательность.
            // -------------------------------------------------

            return BuildResult(
                field,
                regions,
                traced,
                regionRanges,
                contours,
                segments);
        }

        private static int ResolveContourRegionId(
    RegionSet regions,
    TracedContoursMap traced,
    TracedContourRange contour,
    int fallbackRegionId)
        {
            if (contour.VertexCount == 0)
                return fallbackRegionId;

            int firstEdge = contour.FirstVertex;

            int firstSpan =
                traced.Edges[firstEdge].SourceSpanIndex;

            int regionId = regions.SpanRegionIds[firstSpan];

            for (int i = 1; i < contour.VertexCount; i++)
            {
                int edgeIndex = contour.FirstVertex + i;

                int spanIndex =
                    traced.Edges[edgeIndex].SourceSpanIndex;

                if (regions.SpanRegionIds[spanIndex] != regionId)
                {
                    throw new InvalidOperationException(
                        $"Contour contains spans from different regions.");
                }
            }

            return regionId;
        }

        private static int CollectNeighborSpans(
            ConnectedHeightfield field,
            RegionSet regions,
            int sourceSpanIndex,
            ContourSide side,
            int currentRegionId,
            Span<BoundaryNeighbor> result)
        {
            if ((uint)sourceSpanIndex >= (uint)field.SpanCount)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(sourceSpanIndex));
            }

            NavigationDirection direction =
                ToNavigationDirection(side);

            int connectionStart =
                field.ConnectionOffsets[sourceSpanIndex];

            int connectionEnd =
                field.ConnectionOffsets[sourceSpanIndex + 1];

            int resultCount = 0;

            // Перебираем ВСЕ связи исходного Span.
            for (int i = connectionStart; i < connectionEnd; i++)
            {
                CompactHeightfieldConnection connection =
                    field.Connections[i];

                if (connection.Direction != direction)
                    continue;

                int targetSpanIndex =
                    connection.TargetSpanIndex;

                if ((uint)targetSpanIndex >= (uint)field.SpanCount)
                {
                    throw new InvalidOperationException(
                        $"Invalid target Span index: {targetSpanIndex}.");
                }

                int targetRegionId =
                    regions.SpanRegionIds[targetSpanIndex];

                // Не рассматриваем пустые и собственные регионы.
                if (targetRegionId < 0 ||
                    targetRegionId == currentRegionId)
                {
                    continue;
                }

                // Защита от повторной регистрации одного Span.
                bool alreadyAdded = false;

                for (int j = 0; j < resultCount; j++)
                {
                    if (result[j].TargetSpanIndex == targetSpanIndex)
                    {
                        alreadyAdded = true;
                        break;
                    }
                }

                if (alreadyAdded)
                    continue;

                if (resultCount >= result.Length)
                {
                    throw new InvalidOperationException(
                        "Neighbor buffer is too small.");
                }

                result[resultCount++] = new BoundaryNeighbor
                {
                    TargetSpanIndex = targetSpanIndex,
                    RegionId = targetRegionId,
                    SharedClearance = connection.SharedClearance,
                    Direction = connection.Direction
                };
            }

            return resultCount;
        }

        private static NavigationDirection ToNavigationDirection(
            ContourSide side)
        {
            return side switch
            {
                ContourSide.XPlus => NavigationDirection.West,
                ContourSide.ZPlus => NavigationDirection.North,
                ContourSide.XMinus => NavigationDirection.East,
                ContourSide.ZMinus => NavigationDirection.South,

                _ => throw new ArgumentOutOfRangeException(
                    nameof(side),
                    side,
                    "Unknown contour side.")
            };
        }

        private static BoundaryContourPlan ProcessContour(
            ConnectedHeightfield field,
            RegionSet regions,
            TracedContoursMap traced,
            TracedContourRange contour,
            int contourIndex,
            int currentRegionId,
            List<BoundarySegmentPlan> segments,
            Dictionary<BoundaryEdgeKey, int> edgeToSegment)
        {
            int vertexCount = contour.VertexCount;

            BoundaryContourPlan result = new()
            {
                RegionId = currentRegionId,
                Type = contour.Type,
                FirstTracedEdgeIndex = contour.FirstVertex,
                EdgeNeighborRanges =
        new BoundaryEdgeNeighborRange[vertexCount],

                EdgeConnectionKeyRanges =
        new BoundaryEdgeKeyRange[vertexCount]
            };

            if (vertexCount == 0)
                return result;

            if (vertexCount < 3)
            {
                throw new InvalidOperationException(
                    $"Contour {contourIndex} contains less than 3 vertices.");
            }

            BoundaryNeighbor[] neighborBuffer =
                ArrayPool<BoundaryNeighbor>.Shared.Rent(
                    Math.Max(1, field.ConnectionCount));

            try
            {
                // =============================================
                // 1. Собираем ВСЕХ соседей каждого ребра.
                // =============================================

                for (int i = 0; i < vertexCount; i++)
                {
                    int edgeIndex = contour.FirstVertex + i;

                    TracedContourEdge edge =
                        traced.Edges[edgeIndex];

                    int neighborCount = CollectNeighborSpans(
                        field,
                        regions,
                        edge.SourceSpanIndex,
                        edge.Side,
                        currentRegionId,
                        neighborBuffer);

                    Array.Sort(
                        neighborBuffer,
                        0,
                        neighborCount,
                        BoundaryNeighborComparer.Instance);

                    int firstKey = result.EdgeConnectionKeys.Count;

                    for (int j = 0; j < neighborCount; j++)
                    {
                        BoundaryNeighbor neighbor = neighborBuffer[j];

                        result.EdgeConnectionKeys.Add(
                            CreateBoundaryEdgeKey(
                                edge.SourceSpanIndex,
                                neighbor.Direction,
                                neighbor.TargetSpanIndex));
                    }

                    result.EdgeConnectionKeyRanges[i] =
                        new BoundaryEdgeKeyRange
                        {
                            FirstKey = firstKey,
                            KeyCount = neighborCount
                        };

                    int firstNeighbor = result.EdgeNeighbors.Count;

                    for (int j = 0; j < neighborCount; j++)
                    {
                        result.EdgeNeighbors.Add(neighborBuffer[j]);
                    }

                    result.EdgeNeighborRanges[i] =
                        new BoundaryEdgeNeighborRange
                        {
                            FirstNeighbor = firstNeighbor,
                            NeighborCount = neighborCount
                        };
                }
            }
            finally
            {
                ArrayPool<BoundaryNeighbor>.Shared.Return(
                    neighborBuffer);
            }

            // =============================================
            // 2. Определяем точку начала обхода.
            // =============================================

            int startEdge = FindStartEdge(
                result,
                traced,
                contour);

            // =============================================
            // 3. Разбиваем контур на сегменты.
            // =============================================

            int processedEdges = 0;
            int sequenceIndex = 0;
            int cursor = startEdge;

            while (processedEdges < vertexCount)
            {
                BoundaryEdgeNeighborRange currentRange =
                    result.EdgeNeighborRanges[cursor];

                int runStart = cursor;
                int runCount = 1;

                // Ищем последовательность рёбер,
                // имеющих одинаковый набор соседних регионов.

                while (processedEdges + runCount < vertexCount)
                {
                    int next = (cursor + runCount) % vertexCount;

                    BoundaryEdgeNeighborRange nextRange =
                        result.EdgeNeighborRanges[next];

                    // Сегменты могут объединяться только тогда,
                    // когда у соседних рёбер одинаковый набор RegionId.
                    if (!AreNeighborSetsEqual(
                            result.EdgeNeighbors,
                            currentRange,
                            nextRange))
                    {
                        break;
                    }

                    runCount++;
                }

                bool isClosed = runCount == vertexCount;

                // Получаем исходные вершины сегмента.
                TracedContourVertex[] sourceVertices =
                    BuildSegmentVertices(
                        traced,
                        contour,
                        runStart,
                        runCount,
                        isClosed);

                // Получаем уникальные RegionId всех соседей.
                int[] neighborRegionIds =
                    GetNeighborRegionIds(
                        result,
                        runStart,
                        runCount,
                        vertexCount);

                BoundarySegmentReference reference;

                if (neighborRegionIds.Length > 0)
                {
                    // Собираем физические связи всех рёбер сегмента.
                    BoundarySegmentEdgeKey[] runKeys =
                        BuildSegmentKeys(
                            result,
                            runStart,
                            runCount,
                            vertexCount);

                    // Ищем уже зарегистрированную общую геометрию
                    // или создаём новую.
                    reference = RegisterSharedSegment(
                        currentRegionId,
                        neighborRegionIds,
                        sequenceIndex,
                        sourceVertices,
                        runKeys,
                        isClosed,
                        segments,
                        edgeToSegment);
                }
                else
                {
                    // Нет соседей — независимая внешняя граница.
                    int segmentIndex = segments.Count;

                    segments.Add(
                        new BoundarySegmentPlan
                        {
                            OwnerRegionId = currentRegionId,

                            NeighborRegionIds = Array.Empty<int>(),

                            IsClosed = isClosed,

                            SourceVertices = sourceVertices,
                        });

                    reference = new BoundarySegmentReference
                    {
                        SegmentIndex = segmentIndex,
                        SequenceIndex = sequenceIndex,
                        Reversed = false,
                    };
                }

                reference.StartContourEdge = runStart;
                reference.EdgeCount = runCount;

                result.References.Add(reference);

                processedEdges += runCount;

                cursor = (cursor + runCount) % vertexCount;

                sequenceIndex++;
            }

            return result;
        }

        private static void AddConnectionKeys(
    ConnectedHeightfield field,
    RegionSet regions,
    int currentRegionId,
    int[] neighborRegionIds,
    TracedContourEdge edge,
    List<BoundaryEdgeKey> result)
        {
            int sourceSpanIndex = edge.SourceSpanIndex;
            NavigationDirection direction =
                ToNavigationDirection(edge.Side);

            int firstConnection =
                field.ConnectionOffsets[sourceSpanIndex];

            int endConnection =
                field.ConnectionOffsets[sourceSpanIndex + 1];

            for (int i = firstConnection; i < endConnection; i++)
            {
                CompactHeightfieldConnection connection =
                    field.Connections[i];

                if (connection.Direction != direction)
                    continue;

                int targetSpanIndex = connection.TargetSpanIndex;

                int targetRegionId =
                    regions.SpanRegionIds[targetSpanIndex];

                if (targetRegionId < 0 ||
                    targetRegionId == currentRegionId)
                    continue;

                if (Array.IndexOf(neighborRegionIds, targetRegionId) < 0)
                    continue;

                result.Add(new BoundaryEdgeKey(
                    new BoundaryFaceId(
                        sourceSpanIndex,
                        direction),

                    new BoundaryFaceId(
                        targetSpanIndex,
                        Opposite(direction))));
            }
        }

        private static NavigationDirection Opposite(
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

        private static BoundarySegmentReference RegisterSharedSegment(
            int currentRegionId,
            int[] neighborRegionIds,
            int sequenceIndex,
            TracedContourVertex[] sourceVertices,
            BoundarySegmentEdgeKey[] edgeKeys,
            bool isClosed,
            List<BoundarySegmentPlan> segments,
            Dictionary<BoundaryEdgeKey, int> edgeToSegment)
        {
            int candidateSegment = -1;
            int foundEdges = 0;

            for (int i = 0; i < edgeKeys.Length; i++)
            {
                BoundaryEdgeKey key = edgeKeys[i].Key;

                if (!edgeToSegment.TryGetValue(
                    key,
                    out int segmentIndex))
                {
                    continue;
                }

                foundEdges++;

                if (candidateSegment < 0)
                {
                    candidateSegment = segmentIndex;
                }
                else if (candidateSegment != segmentIndex)
                {
                    throw new InvalidOperationException(
                        "A boundary run references multiple existing segments.");
                }
            }

            // ---------------------------------------------
            // Граница ещё не зарегистрирована.
            // ---------------------------------------------

            if (candidateSegment < 0)
            {
                int newSegmentIndex = segments.Count;

                BoundarySegmentPlan segment = new()
                {
                    OwnerRegionId = currentRegionId,
                    NeighborRegionIds = neighborRegionIds,

                    IsClosed = isClosed,

                    SourceVertices = sourceVertices,
                    ConnectionKeys = edgeKeys
                };

                segments.Add(segment);

                for (int i = 0; i < edgeKeys.Length; i++)
                {
                    if (!edgeToSegment.TryAdd(
                        edgeKeys[i].Key,
                        newSegmentIndex))
                    {
                        throw new InvalidOperationException(
                            "Physical boundary connection is already registered.");
                    }
                }

                return new BoundarySegmentReference
                {
                    SegmentIndex = newSegmentIndex,
                    SequenceIndex = sequenceIndex,
                    Reversed = false,
                };
            }

            // ---------------------------------------------
            // Граница уже существует.
            // ---------------------------------------------

            if (foundEdges != edgeKeys.Length)
            {
                throw new InvalidOperationException(
                    "Only a part of the shared boundary was registered.");
            }

            BoundarySegmentPlan existing =
                segments[candidateSegment];

            if (existing.ConnectionKeys == null ||
                existing.ConnectionKeys.Length != edgeKeys.Length)
            {
                throw new InvalidOperationException(
                    "Shared boundary connection count mismatch.");
            }

            // Проверяем полный набор физических соединений.
            // Порядок исходных contour edges значения не имеет.

            for (int i = 0; i < edgeKeys.Length; i++)
            {
                if (!existing.ConnectionKeys[i].Key.Equals(edgeKeys[i].Key))
                {
                    throw new InvalidOperationException(
                        "Shared boundary topology does not match.");
                }
            }

            if (!ContainsRegion(
                    existing.NeighborRegionIds,
                    currentRegionId) ||
                !ContainsRegion(
                    neighborRegionIds,
                    existing.OwnerRegionId))
            {
                throw new InvalidOperationException(
                    "Shared boundary region mismatch.");
            }

            if (existing.IsClosed != isClosed)
            {
                throw new InvalidOperationException(
                    "Shared boundary closure mismatch.");
            }

            bool forward = HasSameOrientation(
                existing.SourceVertices,
                sourceVertices,
                isClosed,
                false);

            bool reverse = HasSameOrientation(
                existing.SourceVertices,
                sourceVertices,
                isClosed,
                true);

            if (forward == reverse)
            {
                throw new InvalidOperationException(
                    "Cannot determine shared boundary orientation.");
            }

            return new BoundarySegmentReference
            {
                SegmentIndex = candidateSegment,
                SequenceIndex = sequenceIndex,
                Reversed = reverse,
            };
        }


        private static bool ContainsRegion(
    int[] regionIds,
    int regionId)
        {
            for (int i = 0; i < regionIds.Length; i++)
            {
                if (regionIds[i] == regionId)
                    return true;
            }

            return false;
        }

        private static bool MatchesForward(
            BoundaryEdgeKey[] original,
            BoundaryEdgeKey[] current)
        {
            if (original == null ||
                original.Length != current.Length)
                return false;

            for (int i = 0; i < original.Length; i++)
            {
                if (original[i] != current[i])
                    return false;
            }

            return true;
        }

        private static bool MatchesReverse(
            BoundaryEdgeKey[] original,
            BoundaryEdgeKey[] current,
            bool isClosed)
        {
            if (original == null ||
                original.Length != current.Length)
                return false;

            int count = original.Length;

            for (int i = 0; i < count; i++)
            {
                // Для замкнутого сегмента начало
                // уже канонизировано по минимальному ключу.
                //
                // Поэтому обратный обход:
                // 0, count-1, count-2, ..., 1.

                int index = isClosed
                    ? (count - i) % count
                    : count - 1 - i;

                if (original[index] != current[i])
                    return false;
            }

            return true;
        }

        private static bool HasSameOrientation(
            TracedContourVertex[] original,
            TracedContourVertex[] current,
            bool isClosed,
            bool reversed)
        {
            if (original == null ||
                current == null ||
                original.Length < 2 ||
                current.Length < 2)
            {
                return false;
            }

            if (isClosed)
            {
                float originalArea = CalculateSignedAreaXZ(original);
                float currentArea = CalculateSignedAreaXZ(current);

                if (MathF.Abs(originalArea) < 0.000001f ||
                    MathF.Abs(currentArea) < 0.000001f)
                {
                    return false;
                }

                bool sameOrientation =
                    (originalArea > 0f) == (currentArea > 0f);

                return reversed
                    ? !sameOrientation
                    : sameOrientation;
            }

            if (reversed)
            {
                return SameGridPosition(original[0], current[^1]) &&
                       SameGridPosition(original[^1], current[0]);
            }

            return SameGridPosition(original[0], current[0]) &&
                   SameGridPosition(original[^1], current[^1]);
        }

        private static bool SameGridPosition(
            TracedContourVertex a,
            TracedContourVertex b)
        {
            return a.GridX == b.GridX &&
                   a.GridZ == b.GridZ;
        }

        private static float CalculateSignedAreaXZ(
            TracedContourVertex[] vertices)
        {
            double area = 0d;

            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 a = vertices[i].Position;
                Vector3 b = vertices[(i + 1) % vertices.Length].Position;

                area += (double)a.X * b.Z - (double)b.X * a.Z;
            }

            return (float)(area * 0.5d);
        }


        private static void SimplifySegments(
    List<BoundarySegmentPlan> segments,
    float cellSize,
    BoundaryExtractionSettings settings)
        {
            for (int segmentIndex = 0;
                 segmentIndex < segments.Count;
                 segmentIndex++)
            {
                BoundarySegmentPlan segment =
                    segments[segmentIndex];

                TracedContourVertex[] source =
                    segment.SourceVertices;

                int count = source.Length;

                Vector3[] positions =
                    ArrayPool<Vector3>.Shared.Rent(count);

                int[] retainedIndices =
                    ArrayPool<int>.Shared.Rent(count);

                try
                {
                    for (int i = 0; i < count; i++)
                        positions[i] = source[i].Position;

                    // -----------------------------------------
                    // Считаем среднее отклонение.
                    // -----------------------------------------

                    segment.MeanDeviation = segment.IsClosed
                        ? RamerDouglasPeucker.CalculateMeanDeviationClosed(
                            positions.AsSpan(0, count))
                        : RamerDouglasPeucker.CalculateMeanDeviationOpen(
                            positions.AsSpan(0, count));

                    // -----------------------------------------
                    // Получаем индивидуальный Epsilon.
                    // -----------------------------------------

                    segment.Epsilon =
                        settings.CalculateEpsilon(
                            segment.MeanDeviation,
                            cellSize);

                    // -----------------------------------------
                    // Запускаем RDP.
                    // -----------------------------------------

                    int resultCount = segment.IsClosed
                        ? RamerDouglasPeucker.SimplifyClosed(
                            positions.AsSpan(0, count),
                            segment.Epsilon,
                            retainedIndices)
                        : RamerDouglasPeucker.SimplifyOpen(
                            positions.AsSpan(0, count),
                            segment.Epsilon,
                            retainedIndices);

                    // -----------------------------------------
                    // Сохраняем исходные вершины.
                    // -----------------------------------------

                    segment.ResultSourceIndices = new int[resultCount];
                    segment.ResultVertices =
                        new TracedContourVertex[resultCount];

                    for (int i = 0; i < resultCount; i++)
                    {
                        int sourceIndex = retainedIndices[i];

                        segment.ResultSourceIndices[i] = sourceIndex;
                        segment.ResultVertices[i] = source[sourceIndex];
                    }
                }
                finally
                {
                    ArrayPool<Vector3>.Shared.Return(positions);
                    ArrayPool<int>.Shared.Return(retainedIndices);
                }
            }
        }

        private static ContourBoundaryMap BuildResult(
            ConnectedHeightfield field,
            RegionSet regions,
            TracedContoursMap traced,
            List<ContourBoundaryRegionRange> regionRanges,
            List<BoundaryContourPlan> contours,
            List<BoundarySegmentPlan> segments)
        {
            List<ContourBoundaryContourRange> outputContours = new();
            List<TracedContourVertex> outputVertices = new();

            foreach (BoundaryContourPlan contour in contours)
            {
                int firstVertex = outputVertices.Count;

                AppendContour(
                    contour,
                    segments,
                    outputVertices,
                    firstVertex);

                // Если контур состоит из нескольких открытых сегментов,
                // последний сегмент возвращается к начальной вершине.
                //
                // AppendContour добавляет эту вершину в конце обхода.
                // Удаляем её без сравнения координат.

                if (contour.References.Count > 1)
                {
                    int vertexCount =
                        outputVertices.Count - firstVertex;

                    if (vertexCount < 3)
                    {
                        throw new InvalidOperationException(
                            $"Contour of region {contour.RegionId} " +
                            "contains less than 3 vertices.");
                    }

                    outputVertices.RemoveAt(outputVertices.Count - 1);
                }

                outputContours.Add(
                    new ContourBoundaryContourRange
                    {
                        FirstVertex = firstVertex,
                        VertexCount = outputVertices.Count - firstVertex,
                        Type = contour.Type
                    });
            }

            // Преобразуем физические Span-связи
            // в связи результирующих граней.
            List<ContourBoundaryConnection> connections =
                BuildFaceConnections(
                    field,
                    regions,
                    traced,
                    contours);

            ContourBoundaryMap result = new();

            try
            {
                result.ConnectionCount = connections.Count;
                result.Connections = result.ConnectionCount > 0
                    ? ArrayPool<ContourBoundaryConnection>.Shared.Rent(
                        result.ConnectionCount)
                    : Array.Empty<ContourBoundaryConnection>();

                result.RegionCount = regionRanges.Count;
                result.ContourCount = outputContours.Count;
                result.VertexCount = outputVertices.Count;

                result.Regions = result.RegionCount > 0
                    ? ArrayPool<ContourBoundaryRegionRange>.Shared.Rent(
                        result.RegionCount)
                    : Array.Empty<ContourBoundaryRegionRange>();

                result.Contours = result.ContourCount > 0
                    ? ArrayPool<ContourBoundaryContourRange>.Shared.Rent(
                        result.ContourCount)
                    : Array.Empty<ContourBoundaryContourRange>();

                result.Vertices = result.VertexCount > 0
                    ? ArrayPool<TracedContourVertex>.Shared.Rent(
                        result.VertexCount)
                    : Array.Empty<TracedContourVertex>();

                for (int i = 0; i < result.RegionCount; i++)
                    result.Regions[i] = regionRanges[i];

                for (int i = 0; i < result.ContourCount; i++)
                    result.Contours[i] = outputContours[i];

                for (int i = 0; i < result.VertexCount; i++)
                    result.Vertices[i] = outputVertices[i];

                for (int i = 0; i < result.ConnectionCount; i++)
                    result.Connections[i] = connections[i];

                return result;
            }
            catch
            {
                result.Dispose();
                throw;
            }
        }

        private static BoundaryEdgeKey CreateBoundaryEdgeKey(
    int sourceSpanIndex,
    NavigationDirection direction,
    int targetSpanIndex)
        {
            return new BoundaryEdgeKey(
                new BoundaryFaceId(
                    sourceSpanIndex,
                    direction),

                new BoundaryFaceId(
                    targetSpanIndex,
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

                _ => throw new ArgumentOutOfRangeException(
                    nameof(direction))
            };
        }

        private static void AppendContour(
            BoundaryContourPlan contour,
            List<BoundarySegmentPlan> segments,
            List<TracedContourVertex> output,
            int firstVertex)
        {
            int contourEdgeCount = contour.EdgeNeighborRanges.Length;

            contour.OriginalEdgeToFace = new int[contourEdgeCount];
            Array.Fill(contour.OriginalEdgeToFace, -1);

            int referenceCount = contour.References.Count;

            for (int i = 0; i < referenceCount; i++)
            {
                BoundarySegmentReference reference = contour.References[i];

                if (reference.SequenceIndex != i)
                {
                    throw new InvalidOperationException(
                        "Invalid boundary segment sequence.");
                }

                BoundarySegmentPlan segment =
                    segments[reference.SegmentIndex];

                TracedContourVertex[] vertices = segment.ResultVertices;
                int count = vertices.Length;

                if (count == 0)
                    continue;

                bool hasConnectionKeys =
                    segment.ConnectionKeys != null &&
                    segment.ConnectionKeys.Length > 0;

                if (segment.IsClosed)
                {
                    if (referenceCount != 1 || output.Count != firstVertex)
                    {
                        throw new InvalidOperationException(
                            "Closed segment cannot be combined with other segments.");
                    }

                    int startIndex = 0;

                    int direction = reference.Reversed ? -1 : 1;

                    if (hasConnectionKeys)
                    {
                        MapSharedClosedSegmentEdges(
                            contour,
                            reference,
                            segment,
                            firstVertex,
                            startIndex,
                            direction);
                    }
                    else
                    {
                        MapClosedSegmentEdges(
                            contour,
                            reference,
                            segment,
                            firstVertex,
                            startIndex,
                            direction);
                    }

                    for (int j = 0; j < count; j++)
                    {
                        int index = (startIndex + direction * j) % count;

                        if (index < 0)
                            index += count;

                        output.Add(vertices[index]);
                    }

                    continue;
                }

                int firstReferenceVertexIndex = reference.Reversed
                    ? count - 1
                    : 0;

                bool joinsPrevious = output.Count > firstVertex;

                if (joinsPrevious)
                {
                    BoundarySegmentReference previousReference =
                        contour.References[i - 1];

                    int expectedStart =
                        (previousReference.StartContourEdge +
                         previousReference.EdgeCount) % contourEdgeCount;

                    if (reference.StartContourEdge != expectedStart)
                    {
                        throw new InvalidOperationException(
                            "Boundary segments are not consecutive in the original contour.");
                    }
                }

                int firstFace = joinsPrevious
                    ? output.Count - 1
                    : output.Count;

                if (hasConnectionKeys)
                {
                    MapSharedOpenSegmentEdges(
                        contour,
                        reference,
                        segment,
                        firstFace);
                }
                else
                {
                    MapOpenSegmentEdges(
                        contour,
                        reference,
                        segment,
                        firstFace);
                }

                for (int j = 0; j < count; j++)
                {
                    // Начальная вершина следующего сегмента —
                    // это уже добавленная конечная вершина предыдущего.
                    if (joinsPrevious && j == 0)
                        continue;

                    int index = reference.Reversed
                        ? count - 1 - j
                        : j;

                    output.Add(vertices[index]);
                }
            }

            for (int i = 0; i < contour.OriginalEdgeToFace.Length; i++)
            {
                if (contour.OriginalEdgeToFace[i] < 0)
                {
                    throw new InvalidOperationException(
                        $"Original contour edge {i} was not assigned to a resulting face.");
                }
            }
        }

        private static void MapSharedOpenSegmentEdges(
    BoundaryContourPlan contour,
    BoundarySegmentReference reference,
    BoundarySegmentPlan segment,
    int firstFace)
        {
            int[] retained = segment.ResultSourceIndices;

            int resultCount = retained.Length;

            if (resultCount < 2)
            {
                throw new InvalidOperationException(
                    "Open segment must contain at least two retained vertices.");
            }

            Dictionary<BoundaryEdgeKey, int> keyToFace =
                new(segment.ConnectionKeys.Length);

            for (int interval = 0; interval < resultCount - 1; interval++)
            {
                int firstSourceEdge = retained[interval];
                int lastSourceEdge = retained[interval + 1];

                int faceOffset = reference.Reversed
                    ? resultCount - 2 - interval
                    : interval;

                int faceIndex = firstFace + faceOffset;

                for (int i = 0; i < segment.ConnectionKeys.Length; i++)
                {
                    BoundarySegmentEdgeKey connectionKey =
                        segment.ConnectionKeys[i];

                    int sourceEdge = connectionKey.SourceEdgeIndex;

                    if (sourceEdge < firstSourceEdge ||
                        sourceEdge >= lastSourceEdge)
                    {
                        continue;
                    }

                    AddKeyToFace(
                        keyToFace,
                        connectionKey.Key,
                        faceIndex);
                }
            }

            MapContourEdgesByKeys(
                contour,
                reference,
                keyToFace);
        }

        private static void MapSharedClosedSegmentEdges(
    BoundaryContourPlan contour,
    BoundarySegmentReference reference,
    BoundarySegmentPlan segment,
    int firstVertex,
    int startIndex,
    int direction)
        {
            int[] retained = segment.ResultSourceIndices;

            int resultCount = retained.Length;
            int sourceEdgeCount = segment.SourceVertices.Length;

            if (resultCount < 3)
            {
                throw new InvalidOperationException(
                    "Closed segment must contain at least three retained vertices.");
            }

            Dictionary<BoundaryEdgeKey, int> keyToFace =
                new(segment.ConnectionKeys.Length);

            for (int outputEdge = 0;
                 outputEdge < resultCount;
                 outputEdge++)
            {
                int currentRetained =
                    (startIndex + direction * outputEdge) % resultCount;

                if (currentRetained < 0)
                    currentRetained += resultCount;

                int interval = direction > 0
                    ? currentRetained
                    : (currentRetained - 1 + resultCount) % resultCount;

                int sourceEdge = retained[interval];

                int intervalEnd =
                    retained[(interval + 1) % resultCount];

                int faceIndex = firstVertex + outputEdge;

                int processed = 0;

                while (sourceEdge != intervalEnd)
                {
                    AddSourceEdgeKeysToFace(
                        segment,
                        sourceEdge,
                        faceIndex,
                        keyToFace);

                    sourceEdge = (sourceEdge + 1) % sourceEdgeCount;

                    processed++;

                    if (processed > sourceEdgeCount)
                    {
                        throw new InvalidOperationException(
                            "Invalid closed segment source edge interval.");
                    }
                }
            }

            MapContourEdgesByKeys(
                contour,
                reference,
                keyToFace);
        }

        private static void AddSourceEdgeKeysToFace(
    BoundarySegmentPlan segment,
    int sourceEdgeIndex,
    int faceIndex,
    Dictionary<BoundaryEdgeKey, int> keyToFace)
        {
            for (int i = 0; i < segment.ConnectionKeys.Length; i++)
            {
                BoundarySegmentEdgeKey connectionKey =
                    segment.ConnectionKeys[i];

                if (connectionKey.SourceEdgeIndex != sourceEdgeIndex)
                    continue;

                AddKeyToFace(
                    keyToFace,
                    connectionKey.Key,
                    faceIndex);
            }
        }

        private static void AddKeyToFace(
            Dictionary<BoundaryEdgeKey, int> keyToFace,
            BoundaryEdgeKey key,
            int faceIndex)
        {
            if (!keyToFace.TryAdd(key, faceIndex))
            {
                int existingFace = keyToFace[key];

                if (existingFace != faceIndex)
                {
                    throw new InvalidOperationException(
                        "One physical connection maps to multiple resulting faces.");
                }
            }
        }

        private static void MapContourEdgesByKeys(
            BoundaryContourPlan contour,
            BoundarySegmentReference reference,
            Dictionary<BoundaryEdgeKey, int> keyToFace)
        {
            int contourEdgeCount = contour.OriginalEdgeToFace.Length;

            for (int i = 0; i < reference.EdgeCount; i++)
            {
                int contourEdge =
                    (reference.StartContourEdge + i) % contourEdgeCount;

                BoundaryEdgeKeyRange range =
                    contour.EdgeConnectionKeyRanges[contourEdge];

                if (range.KeyCount == 0)
                {
                    throw new InvalidOperationException(
                        $"Contour edge {contourEdge} has no physical connection keys.");
                }

                int faceIndex = -1;

                for (int j = 0; j < range.KeyCount; j++)
                {
                    BoundaryEdgeKey key =
                        contour.EdgeConnectionKeys[range.FirstKey + j];

                    if (!keyToFace.TryGetValue(key, out int mappedFace))
                    {
                        throw new InvalidOperationException(
                            "Contour connection has no resulting face.");
                    }

                    if (faceIndex < 0)
                    {
                        faceIndex = mappedFace;
                    }
                    else if (faceIndex != mappedFace)
                    {
                        throw new InvalidOperationException(
                            "One contour edge maps to multiple resulting faces.");
                    }
                }

                AssignOriginalEdgeFace(
                    contour,
                    contourEdge,
                    faceIndex);
            }
        }

        private static void MapOpenSegmentEdges(
            BoundaryContourPlan contour,
            BoundarySegmentReference reference,
            BoundarySegmentPlan segment,
            int firstFace)
        {
            int[] retained = segment.ResultSourceIndices;
            int sourceEdgeCount = reference.EdgeCount;
            int contourEdgeCount = contour.OriginalEdgeToFace.Length;

            if (retained == null || retained.Length < 2)
            {
                throw new InvalidOperationException(
                    "Open segment must contain at least two retained vertices.");
            }

            // RDP возвращает индексы в исходном порядке.
            // Каждый интервал между соседними retained-вершинами
            // становится одной результирующей гранью.
            for (int interval = 0; interval < retained.Length - 1; interval++)
            {
                int firstSourceEdge = retained[interval];
                int lastSourceEdge = retained[interval + 1];

                int outputFaceOffset = reference.Reversed
                    ? retained.Length - 2 - interval
                    : interval;

                int faceIndex = firstFace + outputFaceOffset;

                for (int canonicalEdge = firstSourceEdge;
                     canonicalEdge < lastSourceEdge;
                     canonicalEdge++)
                {
                    int referenceEdge = reference.Reversed
                        ? sourceEdgeCount - 1 - canonicalEdge
                        : canonicalEdge;

                    int contourEdge =
                        (reference.StartContourEdge + referenceEdge) % contourEdgeCount;

                    AssignOriginalEdgeFace(
                        contour,
                        contourEdge,
                        faceIndex);
                }
            }
        }

        private static void MapClosedSegmentEdges(
            BoundaryContourPlan contour,
            BoundarySegmentReference reference,
            BoundarySegmentPlan segment,
            int firstVertex,
            int startIndex,
            int direction)
        {
            int[] retained = segment.ResultSourceIndices;
            int sourceEdgeCount = reference.EdgeCount;
            int contourEdgeCount = contour.OriginalEdgeToFace.Length;
            int resultCount = retained.Length;

            if (resultCount < 3)
            {
                throw new InvalidOperationException(
                    "Closed segment must contain at least three retained vertices.");
            }

            // Каждое выходное ребро идёт между соседними retained-вершинами.
            // При обратном обходе оно использует тот же исходный интервал,
            // но в обратном направлении.
            for (int outputEdge = 0; outputEdge < resultCount; outputEdge++)
            {
                int currentRetained =
                    (startIndex + direction * outputEdge) % resultCount;
                if (currentRetained < 0)
                    currentRetained += resultCount;

                int interval = direction > 0
                    ? currentRetained
                    : (currentRetained - 1 + resultCount) % resultCount;

                int sourceEdge = retained[interval];
                int intervalEnd = retained[(interval + 1) % resultCount];
                int faceIndex = firstVertex + outputEdge;

                while (sourceEdge != intervalEnd)
                {
                    int referenceEdge = reference.Reversed
                        ? (sourceEdgeCount - sourceEdge) % sourceEdgeCount
                        : sourceEdge;

                    int contourEdge =
                        (reference.StartContourEdge + referenceEdge) % contourEdgeCount;

                    AssignOriginalEdgeFace(
                        contour,
                        contourEdge,
                        faceIndex);

                    sourceEdge = (sourceEdge + 1) % sourceEdgeCount;
                }
            }
        }

        private static void AssignOriginalEdgeFace(
            BoundaryContourPlan contour,
            int originalEdgeIndex,
            int faceIndex)
        {
            int existing = contour.OriginalEdgeToFace[originalEdgeIndex];

            if (existing >= 0 && existing != faceIndex)
            {
                throw new InvalidOperationException(
                    "An original contour edge was assigned to multiple faces.");
            }

            contour.OriginalEdgeToFace[originalEdgeIndex] = faceIndex;
        }

        private static List<ContourBoundaryConnection> BuildFaceConnections(
            ConnectedHeightfield field,
            RegionSet regions,
            TracedContoursMap traced,
            List<BoundaryContourPlan> contours)
        {
            // Ключ — исходная пара (Span, направление границы), значение —
            // индекс результирующей грани, которой принадлежит эта граница.
            Dictionary<SpanSideKey, int> faceBySpanSide = new();

            for (int contourIndex = 0; contourIndex < contours.Count; contourIndex++)
            {
                BoundaryContourPlan contour = contours[contourIndex];

                for (int localEdge = 0;
                     localEdge < contour.OriginalEdgeToFace.Length;
                     localEdge++)
                {
                    int tracedEdgeIndex = contour.FirstTracedEdgeIndex + localEdge;
                    TracedContourEdge tracedEdge = traced.Edges[tracedEdgeIndex];

                    SpanSideKey key = new(
                        tracedEdge.SourceSpanIndex,
                        ToNavigationDirection(tracedEdge.Side));

                    int faceIndex = contour.OriginalEdgeToFace[localEdge];

                    if (faceBySpanSide.TryGetValue(key, out int existingFace))
                    {
                        if (existingFace != faceIndex)
                        {
                            throw new InvalidOperationException(
                                "One source Span side maps to multiple resulting faces.");
                        }

                        continue;
                    }

                    faceBySpanSide.Add(key, faceIndex);
                }
            }

            List<ContourBoundaryConnection> result = new();
            HashSet<FaceConnectionKey> uniqueConnections = new();

            // Теперь каждую физическую связь Span переводим в связь Face.
            for (int tracedEdgeIndex = 0;
                 tracedEdgeIndex < traced.VertexCount;
                 tracedEdgeIndex++)
            {
                TracedContourEdge sourceEdge = traced.Edges[tracedEdgeIndex];
                int sourceSpan = sourceEdge.SourceSpanIndex;
                int sourceRegion = regions.SpanRegionIds[sourceSpan];
                NavigationDirection sourceDirection =
                    ToNavigationDirection(sourceEdge.Side);

                SpanSideKey sourceKey = new(sourceSpan, sourceDirection);
                if (!faceBySpanSide.TryGetValue(sourceKey, out int sourceFace))
                {
                    throw new InvalidOperationException(
                        $"Source Span {sourceSpan} has no traced boundary face " +
                        $"for direction {sourceDirection}.");
                }

                int connectionStart = field.ConnectionOffsets[sourceSpan];
                int connectionEnd = field.ConnectionOffsets[sourceSpan + 1];

                for (int i = connectionStart; i < connectionEnd; i++)
                {
                    CompactHeightfieldConnection physicalConnection =
                        field.Connections[i];

                    if (physicalConnection.Direction != sourceDirection)
                        continue;

                    int targetSpan = physicalConnection.TargetSpanIndex;
                    int targetRegion = regions.SpanRegionIds[targetSpan];

                    if (targetRegion < 0 || targetRegion == sourceRegion)
                        continue;

                    SpanSideKey targetKey = new(
                        targetSpan,
                        Opposite(sourceDirection));

                    if (!faceBySpanSide.TryGetValue(targetKey, out int targetFace))
                    {
                        throw new InvalidOperationException(
                            $"Connected target Span {targetSpan} has no traced boundary face " +
                            $"for direction {Opposite(sourceDirection)}.");
                    }

                    if (sourceFace == targetFace)
                        continue;

                    int faceA = Math.Min(sourceFace, targetFace);
                    int faceB = Math.Max(sourceFace, targetFace);
                    FaceConnectionKey connectionKey = new(faceA, faceB);

                    if (!uniqueConnections.Add(connectionKey))
                        continue;

                    result.Add(new ContourBoundaryConnection
                    {
                        FaceA = faceA,
                        FaceB = faceB
                    });
                }
            }

            return result;
        }


        private static void ValidateInput(
            ConnectedHeightfield field,
            RegionSet regions,
            TracedContoursMap traced,
            BoundaryExtractionSettings settings)
        {
            if (field == null)
                throw new ArgumentNullException(nameof(field));

            if (regions == null)
                throw new ArgumentNullException(nameof(regions));

            if (traced == null)
                throw new ArgumentNullException(nameof(traced));

            if (field.CellSize <= 0f ||
                !float.IsFinite(field.CellSize))
            {
                throw new ArgumentException(
                    "Invalid CellSize.",
                    nameof(field));
            }

            if (field.SpanCount < 0 ||
                field.ConnectionCount < 0)
            {
                throw new ArgumentException(
                    "Invalid ConnectedHeightfield counts.");
            }

            if (field.ConnectionOffsets == null ||
                field.ConnectionOffsets.Length < field.SpanCount + 1)
            {
                throw new ArgumentException(
                    "Invalid ConnectionOffsets.");
            }

            if (field.SpanCount > 0 &&
                (field.Spans == null ||
                 field.Spans.Length < field.SpanCount))
            {
                throw new ArgumentException(
                    "Invalid ConnectedHeightfield spans.");
            }

            if (field.ConnectionCount > 0 &&
                (field.Connections == null ||
                 field.Connections.Length < field.ConnectionCount))
            {
                throw new ArgumentException(
                    "Invalid ConnectedHeightfield connections.");
            }

            if (regions.SpanRegionIds == null ||
                regions.SpanRegionIds.Length < field.SpanCount)
            {
                throw new ArgumentException(
                    "Invalid RegionSet.RegionIds.");
            }

            if (traced.RegionCount < 0 ||
                traced.ContourCount < 0 ||
                traced.VertexCount < 0)
            {
                throw new ArgumentException(
                    "Invalid TracedContoursMap counts.");
            }

            if (traced.RegionCount > 0 &&
                (traced.Regions == null ||
                 traced.Regions.Length < traced.RegionCount))
            {
                throw new ArgumentException(
                    "Invalid traced regions.");
            }

            if (traced.ContourCount > 0 &&
                (traced.Contours == null ||
                 traced.Contours.Length < traced.ContourCount))
            {
                throw new ArgumentException(
                    "Invalid traced contours.");
            }

            if (traced.VertexCount > 0 &&
                (traced.Vertices == null ||
                 traced.Vertices.Length < traced.VertexCount))
            {
                throw new ArgumentException(
                    "Invalid traced vertices.");
            }

            if (traced.VertexCount > 0 &&
                (traced.Edges == null ||
                 traced.Edges.Length < traced.VertexCount))
            {
                throw new ArgumentException(
                    "Invalid traced edges.");
            }

            if (settings.DeviationScaleInCells <= 0f ||
                settings.MinEpsilonInCells < 0f ||
                settings.MaxEpsilonInCells < settings.MinEpsilonInCells)
            {
                throw new ArgumentException(
                    "Invalid boundary extraction settings.");
            }

            for (int i = 0; i < field.SpanCount; i++)
            {
                int start = field.ConnectionOffsets[i];
                int end = field.ConnectionOffsets[i + 1];

                if (start < 0 ||
                    end < start ||
                    end > field.ConnectionCount)
                {
                    throw new ArgumentException(
                        $"Invalid connection range for span {i}.");
                }
            }

            for (int i = 0; i < traced.RegionCount; i++)
            {
                TracedRegionRange region = traced.Regions[i];

                if (region.FirstContour < 0 ||
                    region.ContourCount < 0 ||
                    region.FirstContour > traced.ContourCount - region.ContourCount)
                {
                    throw new ArgumentException(
                        $"Invalid contour range for region {i}.");
                }
            }

            for (int i = 0; i < traced.ContourCount; i++)
            {
                TracedContourRange contour = traced.Contours[i];

                if (contour.FirstVertex < 0 ||
                    contour.VertexCount < 0 ||
                    contour.FirstVertex > traced.VertexCount - contour.VertexCount)
                {
                    throw new ArgumentException(
                        $"Invalid vertex range for contour {i}.");
                }

                if (contour.FirstVertex > traced.VertexCount - contour.VertexCount)
                    continue;
            }
        }


        private static TracedContourVertex[] BuildSegmentVertices(
            TracedContoursMap traced,
            TracedContourRange contour,
            int startEdge,
            int edgeCount,
            bool isClosed)
        {
            int vertexCount = isClosed
                ? edgeCount
                : edgeCount + 1;

            TracedContourVertex[] result =
                new TracedContourVertex[vertexCount];

            for (int i = 0; i < vertexCount; i++)
            {
                int localIndex =
                    (startEdge + i) % contour.VertexCount;

                result[i] =
                    traced.Vertices[contour.FirstVertex + localIndex];
            }

            return result;
        }

        private static BoundarySegmentEdgeKey[] BuildSegmentKeys(
            BoundaryContourPlan contour,
            int startEdge,
            int edgeCount,
            int contourEdgeCount)
        {
            List<BoundarySegmentEdgeKey> keys = new();

            for (int i = 0; i < edgeCount; i++)
            {
                int edgeIndex =
                    (startEdge + i) % contourEdgeCount;

                BoundaryEdgeKeyRange range =
                    contour.EdgeConnectionKeyRanges[edgeIndex];

                for (int j = 0; j < range.KeyCount; j++)
                {
                    BoundaryEdgeKey key =
                        contour.EdgeConnectionKeys[range.FirstKey + j];

                    keys.Add(
                        new BoundarySegmentEdgeKey(
                            key,
                            i));
                }
            }

            if (keys.Count == 0)
            {
                throw new InvalidOperationException(
                    "Shared boundary segment has no connection keys.");
            }

            // Сортируем по физическому соединению.
            keys.Sort();

            // Удаляем дубликаты.
            // Одно физическое соединение не должно встречаться
            // в разных исходных edges одного сегмента.

            int writeIndex = 0;

            for (int readIndex = 0;
                 readIndex < keys.Count;
                 readIndex++)
            {
                BoundarySegmentEdgeKey current = keys[readIndex];

                if (writeIndex > 0)
                {
                    BoundarySegmentEdgeKey previous =
                        keys[writeIndex - 1];

                    if (previous.Key.Equals(current.Key))
                    {
                        if (previous.SourceEdgeIndex != current.SourceEdgeIndex)
                        {
                            throw new InvalidOperationException(
                                "One physical connection belongs to multiple contour edges.");
                        }

                        continue;
                    }
                }

                keys[writeIndex++] = current;
            }

            if (writeIndex < keys.Count)
                keys.RemoveRange(writeIndex, keys.Count - writeIndex);

            return keys.ToArray();
        }

        private static bool AreNeighborSetsEqual(
    List<BoundaryNeighbor> neighbors,
    BoundaryEdgeNeighborRange a,
    BoundaryEdgeNeighborRange b)
        {
            int aIndex = a.FirstNeighbor;
            int aEnd = aIndex + a.NeighborCount;

            int bIndex = b.FirstNeighbor;
            int bEnd = bIndex + b.NeighborCount;

            while (true)
            {
                // Пропускаем повторяющиеся RegionId.
                int regionA = -1;

                if (aIndex < aEnd)
                {
                    regionA = neighbors[aIndex].RegionId;

                    while (aIndex < aEnd &&
                           neighbors[aIndex].RegionId == regionA)
                    {
                        aIndex++;
                    }
                }

                int regionB = -1;

                if (bIndex < bEnd)
                {
                    regionB = neighbors[bIndex].RegionId;

                    while (bIndex < bEnd &&
                           neighbors[bIndex].RegionId == regionB)
                    {
                        bIndex++;
                    }
                }

                if (regionA != regionB)
                    return false;

                if (aIndex >= aEnd && bIndex >= bEnd)
                    return true;
            }
        }

        private static void CollectContourNeighbors(
    ConnectedHeightfield field,
    RegionSet regions,
    TracedContoursMap traced,
    TracedContourRange contour,
    int currentRegionId,
    BoundaryContourPlan plan)
        {
            int vertexCount = contour.VertexCount;

            plan.EdgeNeighborRanges =
                new BoundaryEdgeNeighborRange[vertexCount];

            for (int i = 0; i < vertexCount; i++)
            {
                int edgeIndex = contour.FirstVertex + i;

                TracedContourEdge edge =
                    traced.Edges[edgeIndex];

                int firstNeighbor = plan.EdgeNeighbors.Count;

                CollectEdgeNeighbors(
                    field,
                    regions,
                    edge.SourceSpanIndex,
                    edge.Side,
                    currentRegionId,
                    plan.EdgeNeighbors);

                int neighborCount =
                    plan.EdgeNeighbors.Count - firstNeighbor;

                // Сортируем только соседей текущего ребра.
                plan.EdgeNeighbors.Sort(
                    firstNeighbor,
                    neighborCount,
                    BoundaryNeighborComparer.Instance);

                plan.EdgeNeighborRanges[i] =
                    new BoundaryEdgeNeighborRange
                    {
                        FirstNeighbor = firstNeighbor,
                        NeighborCount = neighborCount
                    };
            }
        }

        private static void CollectEdgeNeighbors(
    ConnectedHeightfield field,
    RegionSet regions,
    int sourceSpanIndex,
    ContourSide side,
    int currentRegionId,
    List<BoundaryNeighbor> output)
        {
            NavigationDirection direction =
                ToNavigationDirection(side);

            int start = field.ConnectionOffsets[sourceSpanIndex];
            int end = field.ConnectionOffsets[sourceSpanIndex + 1];

            for (int i = start; i < end; i++)
            {
                CompactHeightfieldConnection connection =
                    field.Connections[i];

                if (connection.Direction != direction)
                    continue;

                int targetSpanIndex = connection.TargetSpanIndex;

                int targetRegionId = regions.SpanRegionIds[targetSpanIndex];

                if (targetRegionId < 0 ||
                    targetRegionId == currentRegionId)
                {
                    continue;
                }

                // Не допускаем дублирования одного Span.
                bool exists = false;

                for (int j = output.Count - 1; j >= 0; j--)
                {
                    BoundaryNeighbor neighbor = output[j];

                    if (neighbor.TargetSpanIndex == targetSpanIndex)
                    {
                        exists = true;
                        break;
                    }
                }

                if (exists)
                    continue;

                output.Add(new BoundaryNeighbor
                {
                    TargetSpanIndex = targetSpanIndex,
                    RegionId = targetRegionId,
                    SharedClearance = connection.SharedClearance,
                    Direction = connection.Direction
                });
            }
        }

        private static int FindStartEdge(
    BoundaryContourPlan contourPlan,
    TracedContoursMap traced,
    TracedContourRange contour)
        {
            int count = contour.VertexCount;

            // Ищем начало после изменения набора соседей.
            for (int i = 0; i < count; i++)
            {
                int previous = (i + count - 1) % count;

                if (!AreNeighborSetsEqual(
                    contourPlan,
                    i,
                    previous))
                {
                    return i;
                }
            }

            // Весь контур имеет одинаковый набор соседей.
            // Выбираем детерминированную начальную вершину.

            int bestIndex = 0;

            for (int i = 1; i < count; i++)
            {
                TracedContourVertex candidate =
                    traced.Vertices[contour.FirstVertex + i];

                TracedContourVertex best =
                    traced.Vertices[contour.FirstVertex + bestIndex];

                if (candidate.GridZ < best.GridZ ||
                    (candidate.GridZ == best.GridZ &&
                     candidate.GridX < best.GridX) ||
                    (candidate.GridZ == best.GridZ &&
                     candidate.GridX == best.GridX &&
                     candidate.Position.Y < best.Position.Y))
                {
                    bestIndex = i;
                }
            }

            return bestIndex;
        }

        private static bool AreNeighborSetsEqual(
    BoundaryContourPlan contour,
    int edgeA,
    int edgeB)
        {
            BoundaryEdgeNeighborRange a =
                contour.EdgeNeighborRanges[edgeA];

            BoundaryEdgeNeighborRange b =
                contour.EdgeNeighborRanges[edgeB];

            int aIndex = a.FirstNeighbor;
            int bIndex = b.FirstNeighbor;

            int aEnd = aIndex + a.NeighborCount;
            int bEnd = bIndex + b.NeighborCount;

            List<BoundaryNeighbor> neighbors =
                contour.EdgeNeighbors;

            while (aIndex < aEnd && bIndex < bEnd)
            {
                int regionA = neighbors[aIndex].RegionId;
                int regionB = neighbors[bIndex].RegionId;

                if (regionA != regionB)
                    return false;

                // Пропускаем все Span одного региона.
                while (aIndex < aEnd &&
                       neighbors[aIndex].RegionId == regionA)
                {
                    aIndex++;
                }

                while (bIndex < bEnd &&
                       neighbors[bIndex].RegionId == regionB)
                {
                    bIndex++;
                }
            }

            return aIndex == aEnd && bIndex == bEnd;
        }

        private static int[] GetNeighborRegionIds(
            BoundaryContourPlan contour,
            int startEdge,
            int edgeCount,
            int contourEdgeCount)
        {
            HashSet<int> regions = new();

            for (int i = 0; i < edgeCount; i++)
            {
                int edgeIndex =
                    (startEdge + i) % contourEdgeCount;

                BoundaryEdgeNeighborRange range =
                    contour.EdgeNeighborRanges[edgeIndex];

                int end = range.FirstNeighbor + range.NeighborCount;

                for (int j = range.FirstNeighbor; j < end; j++)
                {
                    regions.Add(contour.EdgeNeighbors[j].RegionId);
                }
            }

            int[] result = regions.ToArray();

            Array.Sort(result);

            return result;
        }

        private sealed class BoundaryNeighborComparer :
            IComparer<BoundaryNeighbor>
        {
            public static readonly BoundaryNeighborComparer Instance = new();

            public int Compare(BoundaryNeighbor a, BoundaryNeighbor b)
            {
                int result = a.RegionId.CompareTo(b.RegionId);

                if (result != 0)
                    return result;

                return a.TargetSpanIndex.CompareTo(b.TargetSpanIndex);
            }
        }

        private sealed class BoundarySegmentPlan
        {
            public int OwnerRegionId;

            public int[] NeighborRegionIds;

            public bool IsClosed;

            public BoundarySegmentEdgeKey[] ConnectionKeys;

            public TracedContourVertex[] SourceVertices;
            public TracedContourVertex[] ResultVertices;
            public int[] ResultSourceIndices;

            public float MeanDeviation;
            public float Epsilon;
        }


        private sealed class BoundaryContourPlan
        {
            public BoundaryEdgeKeyRange[] EdgeConnectionKeyRanges;

            public readonly List<BoundaryEdgeKey> EdgeConnectionKeys = new();

            public int RegionId;

            public TracedContourType Type;

            public int FirstTracedEdgeIndex;
            public int[] OriginalEdgeToFace;

            public BoundaryEdgeNeighborRange[] EdgeNeighborRanges;

            public readonly List<BoundaryNeighbor> EdgeNeighbors = new();

            public readonly List<BoundarySegmentReference> References = new();
        }

        private struct BoundaryEdgeKeyRange
        {
            public int FirstKey;
            public int KeyCount;
        }

        private readonly struct BoundarySegmentEdgeKey :
    IComparable<BoundarySegmentEdgeKey>
        {
            public readonly BoundaryEdgeKey Key;

            // Индекс исходного edge внутри сегмента.
            public readonly int SourceEdgeIndex;

            public BoundarySegmentEdgeKey(
                BoundaryEdgeKey key,
                int sourceEdgeIndex)
            {
                Key = key;
                SourceEdgeIndex = sourceEdgeIndex;
            }

            public int CompareTo(BoundarySegmentEdgeKey other)
            {
                int result = Key.CompareTo(other.Key);

                if (result != 0)
                    return result;

                return SourceEdgeIndex.CompareTo(other.SourceEdgeIndex);
            }
        }

        private struct BoundarySegmentReference
        {
            public int SegmentIndex;

            public int SequenceIndex;

            public bool Reversed;

            public int StartContourEdge;
            public int EdgeCount;

        }

        private readonly struct BoundaryEdgeKey :
    IEquatable<BoundaryEdgeKey>,
    IComparable<BoundaryEdgeKey>
        {
            public readonly BoundaryFaceId FaceA;
            public readonly BoundaryFaceId FaceB;

            public BoundaryEdgeKey(
                BoundaryFaceId faceA,
                BoundaryFaceId faceB)
            {
                if (Compare(faceA, faceB) <= 0)
                {
                    FaceA = faceA;
                    FaceB = faceB;
                }
                else
                {
                    FaceA = faceB;
                    FaceB = faceA;
                }
            }

            public static bool operator ==(
    BoundaryEdgeKey left,
    BoundaryEdgeKey right)
            {
                return left.Equals(right);
            }

            public static bool operator !=(
                BoundaryEdgeKey left,
                BoundaryEdgeKey right)
            {
                return !left.Equals(right);
            }

            private static int Compare(
                BoundaryFaceId a,
                BoundaryFaceId b)
            {
                int result = a.SpanIndex.CompareTo(b.SpanIndex);

                if (result != 0)
                    return result;

                return a.Direction.CompareTo(b.Direction);
            }

            public int CompareTo(BoundaryEdgeKey other)
            {
                int result = Compare(FaceA, other.FaceA);

                if (result != 0)
                    return result;

                return Compare(FaceB, other.FaceB);
            }

            public bool Equals(BoundaryEdgeKey other)
            {
                return FaceA.Equals(other.FaceA) &&
                       FaceB.Equals(other.FaceB);
            }

            public override bool Equals(object obj)
            {
                return obj is BoundaryEdgeKey other && Equals(other);
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(FaceA, FaceB);
            }
        }

        private readonly struct BoundaryFaceId :
    IEquatable<BoundaryFaceId>
        {
            public readonly int SpanIndex;
            public readonly NavigationDirection Direction;

            public BoundaryFaceId(
                int spanIndex,
                NavigationDirection direction)
            {
                SpanIndex = spanIndex;
                Direction = direction;
            }

            public bool Equals(BoundaryFaceId other)
            {
                return SpanIndex == other.SpanIndex &&
                       Direction == other.Direction;
            }

            public override bool Equals(object obj)
            {
                return obj is BoundaryFaceId other && Equals(other);
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(SpanIndex, Direction);
            }
        }


        private readonly struct SpanSideKey : IEquatable<SpanSideKey>
        {
            public readonly int SpanIndex;
            public readonly NavigationDirection Direction;

            public SpanSideKey(int spanIndex, NavigationDirection direction)
            {
                SpanIndex = spanIndex;
                Direction = direction;
            }

            public bool Equals(SpanSideKey other)
            {
                return SpanIndex == other.SpanIndex &&
                       Direction == other.Direction;
            }

            public override bool Equals(object obj)
            {
                return obj is SpanSideKey other && Equals(other);
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(SpanIndex, Direction);
            }
        }

        private readonly struct FaceConnectionKey : IEquatable<FaceConnectionKey>
        {
            public readonly int FaceA;
            public readonly int FaceB;

            public FaceConnectionKey(int faceA, int faceB)
            {
                FaceA = faceA;
                FaceB = faceB;
            }

            public bool Equals(FaceConnectionKey other)
            {
                return FaceA == other.FaceA && FaceB == other.FaceB;
            }

            public override bool Equals(object obj)
            {
                return obj is FaceConnectionKey other && Equals(other);
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(FaceA, FaceB);
            }
        }

    }
}


