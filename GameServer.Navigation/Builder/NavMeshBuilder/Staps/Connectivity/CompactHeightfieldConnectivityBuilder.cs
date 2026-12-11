using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CompactHeightfieldGeneration.Models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Connectivity.Meta;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Connectivity.models;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.Connectivity
{
    internal static class CompactHeightfieldConnectivityBuilder
    {
        public static ConnectedHeightfield Build(CompactHeightfield field)
        {
            if (field == null)
                throw new ArgumentNullException(nameof(field));

            ValidateSource(field);

            ConnectedHeightfield result = new ConnectedHeightfield();

            int[] connectionCounts = null;

            try
            {
                // Копируем геометрические данные во владение результата.
                CopyGeometry(field, result);

                // Временный массив для подсчёта соединений.
                connectionCounts = ArrayPool<int>.Shared.Rent(
                    Math.Max(1, field.SpanCount));

                Array.Clear(connectionCounts, 0, field.SpanCount);

                // PASS 1: подсчитываем количество соединений.
                ProcessAllColumns(
                    field,
                    result,
                    connectionCounts,
                    writeConnections: false);

                // Строим диапазоны соединений.
                BuildConnectionOffsets(result, connectionCounts);

                // Выделяем итоговый массив.
                result.Connections = result.ConnectionCount > 0
                    ? ArrayPool<CompactHeightfieldConnection>.Shared.Rent(
                        result.ConnectionCount)
                    : Array.Empty<CompactHeightfieldConnection>();

                // Повторно используем временный массив,
                // теперь он хранит количество уже записанных связей.
                Array.Clear(connectionCounts, 0, field.SpanCount);

                // PASS 2: записываем сами соединения.
                ProcessAllColumns(
                    field,
                    result,
                    connectionCounts,
                    writeConnections: true);

                ValidateWrittenConnections(result, connectionCounts);

                return result;
            }
            catch
            {
                result.Dispose();
                throw;
            }
            finally
            {
                if (connectionCounts != null)
                {
                    ArrayPool<int>.Shared.Return(connectionCounts);
                }
            }
        }

        private static void ProcessAllColumns(
       CompactHeightfield source,
       ConnectedHeightfield result,
       int[] connectionCounts,
       bool writeConnections)
        {
            for (int z = 0; z < source.Depth; z++)
            {
                for (int x = 0; x < source.Width; x++)
                {
                    ProcessNeighborColumn(
                        source, result, x, z, -1, 0,
                        NavigationDirection.West,
                        connectionCounts,
                        writeConnections);

                    ProcessNeighborColumn(
                        source, result, x, z, 0, 1,
                        NavigationDirection.North,
                        connectionCounts,
                        writeConnections);

                    ProcessNeighborColumn(
                        source, result, x, z, 1, 0,
                        NavigationDirection.East,
                        connectionCounts,
                        writeConnections);

                    ProcessNeighborColumn(
                        source, result, x, z, 0, -1,
                        NavigationDirection.South,
                        connectionCounts,
                        writeConnections);
                }
            }
        }

        private static void ValidateWrittenConnections(
    ConnectedHeightfield result,
    int[] connectionCounts)
        {
            for (int i = 0; i < result.SpanCount; i++)
            {
                int expectedCount =
                    result.ConnectionOffsets[i + 1] -
                    result.ConnectionOffsets[i];

                if (connectionCounts[i] != expectedCount)
                {
                    throw new InvalidOperationException(
                        $"Connection count mismatch for Span {i}.");
                }
            }
        }


        private static void CopyGeometry(
    CompactHeightfield source,
    ConnectedHeightfield result)
        {
            int columnCount = checked(source.Width * source.Depth);

            result.Columns =
                ArrayPool<CompactHeightfieldColumn>.Shared.Rent(columnCount);

            Array.Copy(
                source.Columns,
                result.Columns,
                columnCount);

            if (source.SpanCount > 0)
            {
                result.Spans =
                    ArrayPool<ConnectedHeightfieldSpan>.Shared.Rent(
                        source.SpanCount);

                for (int i = 0; i < source.SpanCount; i++)
                {
                    CompactHeightfieldSpan sourceSpan = source.Spans[i];

                    result.Spans[i] = new ConnectedHeightfieldSpan
                    {
                        FloorHeight = sourceSpan.FloorHeight,
                        Clearance = sourceSpan.Clearance,
                        SurfaceNormal = sourceSpan.SurfaceNormal,
                        AreaId = sourceSpan.AreaId,
                    };
                }
            }
            else
            {
                result.Spans = Array.Empty<ConnectedHeightfieldSpan>();
            }

            result.Width = source.Width;
            result.Depth = source.Depth;
            result.SpanCount = source.SpanCount;
            result.CellSize = source.CellSize;
            result.CellHeight = source.CellHeight;
            result.Origin = source.Origin;
        }

        private static void ValidateSource(CompactHeightfield source)
        {
            if (source.Width <= 0 || source.Depth <= 0)
                throw new ArgumentOutOfRangeException(nameof(source));

            int columnCount = checked(source.Width * source.Depth);

            if (source.Columns == null ||
                source.Columns.Length < columnCount)
            {
                throw new ArgumentException(
                    "Invalid CompactHeightfield columns.",
                    nameof(source));
            }

            if (source.SpanCount < 0)
                throw new ArgumentOutOfRangeException(nameof(source.SpanCount));

            if (source.SpanCount > 0 &&
                (source.Spans == null ||
                 source.Spans.Length < source.SpanCount))
            {
                throw new ArgumentException(
                    "Invalid CompactHeightfield spans.",
                    nameof(source));
            }

            for (int i = 0; i < columnCount; i++)
            {
                CompactHeightfieldColumn column = source.Columns[i];

                if (column.FirstSpan < 0 ||
                    column.SpanCount < 0 ||
                    column.SpanCount > source.SpanCount ||
                    column.FirstSpan > source.SpanCount - column.SpanCount)
                {
                    throw new ArgumentException(
                        $"Invalid column range: {i}",
                        nameof(source));
                }
            }
        }

        private static void BuildConnectionOffsets(
            ConnectedHeightfield result,
            int[] connectionCounts)
        {
            result.ConnectionOffsets =
                ArrayPool<int>.Shared.Rent(result.SpanCount + 1);

            result.ConnectionOffsets[0] = 0;

            for (int i = 0; i < result.SpanCount; i++)
            {
                result.ConnectionOffsets[i + 1] =
                    checked(
                        result.ConnectionOffsets[i] +
                        connectionCounts[i]);
            }

            result.ConnectionCount =
                result.ConnectionOffsets[result.SpanCount];
        }

        private static void ProcessNeighborColumn(
            CompactHeightfield source,
            ConnectedHeightfield result,
            int x,
            int z,
            int offsetX,
            int offsetZ,
            NavigationDirection direction,
            int[] connectionCounts,
            bool writeConnections)
        {
            if (!TryGetNeighborColumnIndex(
                x,
                z,
                offsetX,
                offsetZ,
                source.Width,
                source.Depth,
                out int neighborColumnIndex))
            {
                return;
            }

            int currentColumnIndex =
                GetColumnIndex(x, z, source.Width);

            CompactHeightfieldColumn currentColumn =
                source.Columns[currentColumnIndex];

            CompactHeightfieldColumn neighborColumn =
                source.Columns[neighborColumnIndex];

            for (int i = 0; i < currentColumn.SpanCount; i++)
            {
                int currentSpanIndex =
                    currentColumn.FirstSpan + i;

                CompactHeightfieldSpan currentSpan =
                    source.Spans[currentSpanIndex];

                for (int j = 0; j < neighborColumn.SpanCount; j++)
                {
                    int neighborSpanIndex =
                        neighborColumn.FirstSpan + j;

                    CompactHeightfieldSpan neighborSpan =
                        source.Spans[neighborSpanIndex];

                    if (!TryCalculateSharedClearance(
                        currentSpan,
                        neighborSpan,
                        out ushort sharedClearance))
                    {
                        continue;
                    }

                    if (!writeConnections)
                    {
                        // Первый проход: только считаем.
                        connectionCounts[currentSpanIndex] =
                            checked(connectionCounts[currentSpanIndex] + 1);
                    }
                    else
                    {
                        // Второй проход: записываем соединение.
                        int connectionIndex =
                            result.ConnectionOffsets[currentSpanIndex] +
                            connectionCounts[currentSpanIndex];

                        result.Connections[connectionIndex] =
                            new CompactHeightfieldConnection
                            {
                                TargetSpanIndex = neighborSpanIndex,
                                SharedClearance = sharedClearance,
                                Direction = direction
                            };

                        connectionCounts[currentSpanIndex]++;
                    }
                }
            }
        }

        private static bool TryCalculateSharedClearance(
    CompactHeightfieldSpan a,
    CompactHeightfieldSpan b,
    out ushort sharedClearance)
        {
            int aBottom = a.FloorHeight;
            int aTop = a.FloorHeight + a.Clearance;

            int bBottom = b.FloorHeight;
            int bTop = b.FloorHeight + b.Clearance;

            int sharedBottom = Math.Max(aBottom, bBottom);
            int sharedTop = Math.Min(aTop, bTop);

            int clearance = sharedTop - sharedBottom;

            if (clearance <= 0)
            {
                sharedClearance = 0;
                return false;
            }

            sharedClearance = checked((ushort)clearance);

            return true;
        }

        private static bool TryGetNeighborColumnIndex(
            int x,
            int z,
            int offsetX,
            int offsetZ,
            int width,
            int depth,
            out int neighborIndex)
        {
            int neighborX = x + offsetX;
            int neighborZ = z + offsetZ;

            if (neighborX < 0 || neighborX >= width ||
                neighborZ < 0 || neighborZ >= depth)
            {
                neighborIndex = -1;
                return false;
            }

            neighborIndex = GetColumnIndex(
                neighborX,
                neighborZ,
                width);

            return true;
        }
        private static int GetColumnIndex(int x, int z, int width)
        {
            return z * width + x;
        }

    }


}
