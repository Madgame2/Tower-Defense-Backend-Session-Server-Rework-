using GameServer.Navigation._TEMP;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CompactHeightfieldGeneration.Models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Voxelization.Models;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.CompactHeightfieldGeneration
{
    internal static class CompactHeightfieldBuilder
    {
        public static CompactHeightfield Build(Heightfield source)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            ValidateSource(source);

            CompactHeightfield result = new CompactHeightfield();

            try
            {
                CopyMetadata(source, result);

                int columnCount = source.Width * source.Depth;

                result.Columns =
                    ArrayPool<CompactHeightfieldColumn>.Shared.Rent(columnCount);

                Array.Clear(result.Columns, 0, columnCount);

                int compactSpanCount = CountWalkableSpans(source);


                if (compactSpanCount == 0)
                {
                    result.Spans = Array.Empty<CompactHeightfieldSpan>();
                    return result;
                }

                result.Spans =
                    ArrayPool<CompactHeightfieldSpan>.Shared.Rent(compactSpanCount);

                BuildSpans(source, result);

                return result;
            }
            catch
            {
                result.Dispose();
                throw;
            }
        }

        private static void BuildSpans(Heightfield source, CompactHeightfield result)
        {
            int columnCount = source.Width * source.Depth;

            int outputIndex = 0;

            for (int columnIndex = 0; columnIndex < columnCount; columnIndex++)
            {
                HeightfieldColumn sourceColumn =
                    source.Columns[columnIndex];

                CompactHeightfieldColumn outputColumn = default;

                int firstSpan = sourceColumn.FirstSpan;
                int spanCount = sourceColumn.SpanCount;

                for (int i = 0; i < spanCount; i++)
                {
                    int sourceSpanIndex = firstSpan + i;

                    HeightfieldSpan sourceSpan =
                        source.Spans[sourceSpanIndex];

                    // Не создаём поверхности из препятствий.
                    if (sourceSpan.AreaId == NavigationArea.Null)
                        continue;

                    ushort floorHeight = sourceSpan.Max;

                    ushort clearance = CalculateClearance(
                        source.Spans,
                        firstSpan,
                        spanCount,
                        i,
                        floorHeight);

                    if (clearance == 0)
                        continue;

                    if (outputColumn.SpanCount == 0)
                        outputColumn.FirstSpan = outputIndex;

                    result.Spans[outputIndex++] = new CompactHeightfieldSpan
                    {
                        FloorHeight = floorHeight,
                        Clearance = clearance,
                        SurfaceNormal = sourceSpan.SurfaceNormal,
                        AreaId = sourceSpan.AreaId
                    };

                    outputColumn.SpanCount++;
                }

                result.Columns[columnIndex] = outputColumn;
            }

            result.SpanCount = outputIndex;
        }

        private static ushort CalculateClearance(
            HeightfieldSpan[] spans,
            int firstSpan,
            int spanCount,
            int currentSpanIndex,
            ushort floorHeight)
        {

            int clearance = ushort.MaxValue - floorHeight;

            for (int i = 0; i < spanCount; i++)
            {
                if (i == currentSpanIndex)
                    continue;

                HeightfieldSpan other = spans[firstSpan + i];

                if (other.Min <= floorHeight &&
                    other.Max > floorHeight)
                {
                    return 0;
                }

                if (other.Max <= floorHeight)
                    continue;

                int distance = other.Min - floorHeight;

                if (distance < clearance)
                    clearance = distance;
            }

            return (ushort)clearance;
        }

        private static int CountWalkableSpans(Heightfield source)
        {
            int count = 0;
            int columnCount = source.Width * source.Depth;

            for (int columnIndex = 0;
                 columnIndex < columnCount;
                 columnIndex++)
            {
                HeightfieldColumn column =
                    source.Columns[columnIndex];

                for (int i = 0; i < column.SpanCount; i++)
                {
                    HeightfieldSpan span =
                        source.Spans[column.FirstSpan + i];

                    if (span.AreaId == NavigationArea.Null)
                        continue;

                    ushort floorHeight = span.Max;

                    ushort clearance = CalculateClearance(
                        source.Spans,
                        column.FirstSpan,
                        column.SpanCount,
                        i,
                        floorHeight);

                    if (clearance == 0)
                        continue;

                    count++;
                }
            }

            return count;
        }

        private static void CopyMetadata(Heightfield source, CompactHeightfield result)
        {
            result.Width = source.Width;
            result.Depth = source.Depth;

            result.CellSize = source.CellSize;
            result.CellHeight = source.CellHeight;

            result.Origin = source.Origin;
        }

        private static void ValidateSource(Heightfield source)
        {
            if (source.Width <= 0 || source.Depth <= 0)
                throw new ArgumentOutOfRangeException(nameof(source));

            int columnCount = checked(source.Width * source.Depth);

            if (source.Columns == null ||
                source.Columns.Length < columnCount)
            {
                throw new ArgumentException(
                    "Invalid Heightfield columns.",
                    nameof(source));
            }

            if (source.SpanCount < 0)
                throw new ArgumentOutOfRangeException(nameof(source.SpanCount));

            if (source.SpanCount > 0 &&
                (source.Spans == null ||
                 source.Spans.Length < source.SpanCount))
            {
                throw new ArgumentException(
                    "Invalid Heightfield spans.",
                    nameof(source));
            }

            for (int i = 0; i < columnCount; i++)
            {
                HeightfieldColumn column = source.Columns[i];

                if (column.FirstSpan < 0 ||
                    column.SpanCount < 0 ||
                    column.SpanCount > source.SpanCount ||
                    column.FirstSpan > source.SpanCount - column.SpanCount)
                {
                    throw new ArgumentException(
                        $"Invalid Heightfield column: {i}",
                        nameof(source));
                }
            }
        }
    }
}
