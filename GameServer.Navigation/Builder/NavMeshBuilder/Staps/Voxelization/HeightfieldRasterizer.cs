using GameServer.Navigation._TEMP;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Voxelization.Buffer;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Voxelization.Buffer.ValueObjects;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Voxelization.Meta;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Voxelization.Models;
using GameServer.Navigation.Core.Geometry.HitBox;
using GameServer.Navigation.Core.Geometry.HitBox.Meta;
using GameServer.Navigation.Core.Geometry.HitBox.Models;
using GameServer.Navigation.Core.Input;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.Voxelization
{
    internal static class HeightfieldRasterizer
    {
        public static Heightfield Rasterize(
            NavigationChunkData chunk,
            VoxelizationSettings settings)
        {
            if (settings.CellSize <= 0f || settings.CellHeight <= 0f)
                throw new ArgumentOutOfRangeException(nameof(settings));

            Heightfield result = new Heightfield();

            RasterizationBuffer buffer = default;

            try
            {
                RentMemmory(result, chunk, settings);

                result.CellHeight = settings.CellHeight;

                result.Origin = new Vector3(
                    -chunk.Pivot.X * chunk.Size,
                    CalculateOriginY(chunk, settings.CellHeight),
                    -chunk.Pivot.Y * chunk.Size);

                buffer.Initialize();

                RasterizeTerrain(result, chunk, ref buffer);

                RasterizeObstacles(result, chunk, ref buffer);

                BuildSpanBuffer(result, ref buffer);

                return result;
            }
            catch
            {
                result.Dispose();
                throw;
            }
            finally
            {
                buffer.Dispose();
            }
        }

        private static void RasterizeObstacles(
            Heightfield result,
            NavigationChunkData chunk,
            ref RasterizationBuffer buffer)
        {
            ReadOnlySpan<NavigationObstacleData> obstacles =
                chunk.Obstacles.Span;

            for (int i = 0; i < obstacles.Length; i++)
            {
                NavigationObstacleData obstacle = obstacles[i];

                HitBoxData hitBox = obstacle.HitBox;

                switch (hitBox.hitBoxType)
                {
                    case HitBoxType.Capsule:
                        {
                            CapsuleHitBox capsule = hitBox.CapsuleHitBox;

                            // Получаем мировую ориентацию капсулы.
                            Quaternion worldRotation =
                                obstacle.Rotation * capsule.Rotation;

                            // Получаем мировую позицию центра капсулы.
                            Vector3 worldCenter =
                                obstacle.Possition +
                                Vector3.Transform(
                                    capsule.Center,
                                    obstacle.Rotation);

                            // Вычисляем половину центральной оси капсулы.
                            Vector3 axisOffset = Vector3.Transform(
                                new Vector3(0f, capsule.Height * 0.5f, 0f),
                                worldRotation);

                            // Центры нижней и верхней полусфер.
                            Vector3 pointA = worldCenter - axisOffset;
                            Vector3 pointB = worldCenter + axisOffset;

                            int addedSpans = RasterizeCapsule(
                                result,
                                ref buffer,
                                pointA,
                                pointB,
                                capsule.Radius);

                            //Console.WriteLine(
                            //    $"Obstacle {i}\n" +
                            //    $"  Position: {obstacle.Possition}\n" +
                            //    $"  Local Center: {capsule.Center}\n" +
                            //    $"  World Center: {worldCenter}\n" +
                            //    $"  Capsule Height: {capsule.Height}\n" +
                            //    $"  Capsule Radius: {capsule.Radius}\n" +
                            //    $"  Capsule Rotation: {capsule.Rotation}\n" +
                            //    $"  Obstacle Rotation: {obstacle.Rotation}\n" +
                            //    $"  World Rotation: {worldRotation}\n" +
                            //    $"  Axis Offset: {axisOffset}\n" +
                            //    $"  Point A: {pointA}\n" +
                            //    $"  Point B: {pointB}\n" +
                            //    $"  Heightfield Origin: {result.Origin}\n" +
                            //    $"  Added Spans: {addedSpans}");

                            break;
                        }

                    default:
                        throw new NotSupportedException(
                            $"Unsupported hitbox type: {hitBox.hitBoxType}");
                }
            }
        }

        private static int RasterizeCapsule(
    Heightfield heightfield,
    ref RasterizationBuffer buffer,
    Vector3 pointA,
    Vector3 pointB,
    float radius)
        {
            int initialCount = buffer.Count;


            float cellSize = heightfield.CellSize;

            // Горизонтальный AABB капсулы.
            float minX = MathF.Min(pointA.X, pointB.X) - radius;
            float maxX = MathF.Max(pointA.X, pointB.X) + radius;

            float minZ = MathF.Min(pointA.Z, pointB.Z) - radius;
            float maxZ = MathF.Max(pointA.Z, pointB.Z) + radius;

            // Переводим мировые координаты в локальные координаты Heightfield.
            minX -= heightfield.Origin.X; // - 0
            maxX -= heightfield.Origin.X; // - 0

            minZ -= heightfield.Origin.Z; // - 0
            maxZ -= heightfield.Origin.Z; // - 0

            // Проверяем, пересекается ли AABB капсулы с Heightfield.
            float fieldMaxX = heightfield.Width * cellSize;
            float fieldMaxZ = heightfield.Depth * cellSize;

            if (maxX < 0f || minX > fieldMaxX ||
                maxZ < 0f || minZ > fieldMaxZ)
                return buffer.Count - initialCount;
            ;

            int minColumnX = Math.Clamp(
                (int)MathF.Floor(minX / cellSize),
                0,
                heightfield.Width - 1);

            int maxColumnX = Math.Clamp(
                (int)MathF.Floor(maxX / cellSize),
                0,
                heightfield.Width - 1);

            int minColumnZ = Math.Clamp(
                (int)MathF.Floor(minZ / cellSize),
                0,
                heightfield.Depth - 1);

            int maxColumnZ = Math.Clamp(
                (int)MathF.Floor(maxZ / cellSize),
                0,
                heightfield.Depth - 1);

            // Переводим ось капсулы в локальные координаты Heightfield.
            Vector3 localA = pointA;
            Vector3 localB = pointB;

            localA.X -= heightfield.Origin.X;
            localA.Z -= heightfield.Origin.Z;

            localB.X -= heightfield.Origin.X;
            localB.Z -= heightfield.Origin.Z;

            for (int z = minColumnZ; z <= maxColumnZ; z++)
            {
                for (int x = minColumnX; x <= maxColumnX; x++)
                {
                    float columnMinX = x * cellSize;
                    float columnMaxX = columnMinX + cellSize;

                    float columnMinZ = z * cellSize;
                    float columnMaxZ = columnMinZ + cellSize;

                    // Расширяем колонку на радиус капсулы.
                    columnMinX -= radius;
                    columnMaxX += radius;

                    columnMinZ -= radius;
                    columnMaxZ += radius;

                    // Находим часть центральной оси капсулы,
                    // проходящую через расширенную колонку.
                    if (!ClipSegmentToColumn(
                        localA,
                        localB,
                        columnMinX,
                        columnMaxX,
                        columnMinZ,
                        columnMaxZ,
                        out float tMin,
                        out float tMax))
                    {
                        continue;
                    }

                    // Высоты концов получившегося отрезка.
                    float yA = localA.Y + (localB.Y - localA.Y) * tMin;
                    float yB = localA.Y + (localB.Y - localA.Y) * tMax;

                    // Добавляем радиус капсулы по вертикали.
                    float minY = MathF.Min(yA, yB) - radius;
                    float maxY = MathF.Max(yA, yB) + radius;


                    if (TryCreateSpan(
                        minY,
                        maxY,
                        heightfield.Origin.Y,
                        heightfield.CellHeight,
                        areaId: NavigationArea.Null,
                        surfaceNormal: Vector3.Zero,
                        isObstacle: true,
                        out HeightfieldSpan span))
                    {
                        int columnIndex = z * heightfield.Width + x;

                        buffer.Add(columnIndex, span);
                    }
                }
            }

            return buffer.Count - initialCount;
        }

        private static bool ClipSegmentToColumn(
    Vector3 a,
    Vector3 b,
    float minX,
    float maxX,
    float minZ,
    float maxZ,
    out float tMin,
    out float tMax)
        {
            tMin = 0f;
            tMax = 1f;

            float dx = b.X - a.X;
            float dz = b.Z - a.Z;

            if (!ClipSegmentAxis(
                a.X, dx, minX, maxX,
                ref tMin, ref tMax))
                return false;

            if (!ClipSegmentAxis(
                a.Z, dz, minZ, maxZ,
                ref tMin, ref tMax))
                return false;

            return tMin <= tMax;
        }


        private static bool ClipSegmentAxis(
    float origin,
    float direction,
    float min,
    float max,
    ref float tMin,
    ref float tMax)
        {
            if (MathF.Abs(direction) < 0.000001f)
                return origin >= min && origin <= max;

            float t1 = (min - origin) / direction;
            float t2 = (max - origin) / direction;

            if (t1 > t2)
                (t1, t2) = (t2, t1);

            tMin = MathF.Max(tMin, t1);
            tMax = MathF.Min(tMax, t2);

            return tMin <= tMax;
        }

        private static void BuildSpanBuffer(
    Heightfield heightfield,
    ref RasterizationBuffer buffer)
        {
            if (buffer.Count == 0)
            {
                heightfield.Spans = Array.Empty<HeightfieldSpan>();
                heightfield.SpanCount = 0;
                return;
            }

            // Сортируем сначала по колонке, затем по высоте.
            Array.Sort(buffer.Items, 0, buffer.Count);


            // Объединяем пересекающиеся интервалы.
            int mergedCount = 0;

            for (int i = 0; i < buffer.Count; i++)
            {
                RasterizedSpan current = buffer.Items[i];

                if (mergedCount > 0)
                {
                    RasterizedSpan previous = buffer.Items[mergedCount - 1];

                    bool sameColumn =
                        previous.ColumnIndex == current.ColumnIndex;

                    bool sameArea =
                        previous.Span.AreaId == current.Span.AreaId;

                    bool overlaps =
                        current.Span.Min <= previous.Span.Max;

                    if (sameColumn && sameArea && overlaps)
                    {
                        if (current.Span.Max > previous.Span.Max)
                            previous.Span.Max = current.Span.Max;

                        // Объединяем вклад нормалей обоих треугольников.
                        previous.Span.SurfaceNormal += current.Span.SurfaceNormal;

                        buffer.Items[mergedCount - 1] = previous;
                        continue;
                    }
                }

                buffer.Items[mergedCount++] = current;
            }


            // Подготавливаем колонки.
            int columnCount = heightfield.Width * heightfield.Depth;

            Array.Clear(heightfield.Columns, 0, columnCount);

            // Выделяем итоговый массив Span.
            HeightfieldSpan[] spans =
                ArrayPool<HeightfieldSpan>.Shared.Rent(mergedCount);

            int outputIndex = 0;

            for (int i = 0; i < mergedCount; i++)
            {
                RasterizedSpan current = buffer.Items[i];

                int columnIndex = current.ColumnIndex;

                HeightfieldColumn column =
                    heightfield.Columns[columnIndex];

                // Первый Span этой колонки.
                if (column.SpanCount == 0)
                    column.FirstSpan = outputIndex;

                HeightfieldSpan span = current.Span;

                float lengthSquared = span.SurfaceNormal.LengthSquared();

                if (lengthSquared > 0.00000001f)
                {
                    span.SurfaceNormal /= MathF.Sqrt(lengthSquared);
                }

                spans[outputIndex++] = span;

                column.SpanCount++;

                heightfield.Columns[columnIndex] = column;
            }

            heightfield.Spans = spans;
            heightfield.SpanCount = mergedCount;
        }


        private static void RasterizeTerrain(
    Heightfield result,
    NavigationChunkData chunk,
    ref RasterizationBuffer buffer)
        {
            ReadOnlySpan<float> heights = chunk.HeightMap.Span;

            int rowSize = chunk.Size + 1;

            for (int z = 0; z < chunk.Size; z++)
            {
                for (int x = 0; x < chunk.Size; x++)
                {
                    int index = z * rowSize + x;

                    float h00 = heights[index];
                    float h10 = heights[index + 1];

                    float h01 = heights[index + rowSize];
                    float h11 = heights[index + rowSize + 1];

                    RasterizeTriangle(
                        result,
                        ref buffer,
                        x, h00, z,
                        x + 1, h10, z,
                        x, h01, z + 1);

                    RasterizeTriangle(
                        result,
                        ref buffer,
                        x + 1, h10, z,
                        x + 1, h11, z + 1,
                        x, h01, z + 1);
                }
            }
        }


        private static void RasterizeTriangle(
            Heightfield heightfield,
            ref RasterizationBuffer buffer,
            float ax, float ay, float az,
            float bx, float by, float bz,
            float cx, float cy, float cz)
        {
            Vector3 a = new(ax, ay, az);
            Vector3 b = new(bx, by, bz);
            Vector3 c = new(cx, cy, cz);

            // Для текущего порядка вершин Terrain используем
            // обратный порядок аргументов Cross, чтобы нормаль смотрела вверх.
            Vector3 normal = Vector3.Cross(c - a, b - a);

            float normalLengthSquared = normal.LengthSquared();

            if (normalLengthSquared <= 0.00000001f)
                return;

            normal /= MathF.Sqrt(normalLengthSquared);



            float minX = MathF.Min(ax, MathF.Min(bx, cx));
            float maxX = MathF.Max(ax, MathF.Max(bx, cx));

            float minZ = MathF.Min(az, MathF.Min(bz, cz));
            float maxZ = MathF.Max(az, MathF.Max(bz, cz));

            float cellSize = heightfield.CellSize;

            int minColumnX = Math.Clamp(
                (int)MathF.Floor(minX / cellSize) - 1,
                0, heightfield.Width - 1);

            int maxColumnX = Math.Clamp(
                (int)MathF.Floor(maxX / cellSize) + 1,
                0, heightfield.Width - 1);

            int minColumnZ = Math.Clamp(
                (int)MathF.Floor(minZ / cellSize) - 1,
                0, heightfield.Depth - 1);

            int maxColumnZ = Math.Clamp(
                (int)MathF.Floor(maxZ / cellSize) + 1,
                0, heightfield.Depth - 1);

            Span<Vector3> bufferA = stackalloc Vector3[8];
            Span<Vector3> bufferB = stackalloc Vector3[8];

            for (int z = minColumnZ; z <= maxColumnZ; z++)
            {
                for (int x = minColumnX; x <= maxColumnX; x++)
                {
                    float columnMinX = x * cellSize;
                    float columnMaxX = columnMinX + cellSize;

                    float columnMinZ = z * cellSize;
                    float columnMaxZ = columnMinZ + cellSize;

                    int count = ClipTriangleToColumn(
                        ax, ay, az,
                        bx, by, bz,
                        cx, cy, cz,
                        columnMinX, columnMaxX,
                        columnMinZ, columnMaxZ,
                        bufferA, bufferB);

                    if (count < 3)
                        continue;

                    float area = CalculateProjectedArea(bufferA, count);

                    if (area <= 0.000001f)
                        continue;

                    float minY = float.MaxValue;
                    float maxY = float.MinValue;

                    for (int i = 0; i < count; i++)
                    {
                        float y = bufferA[i].Y;

                        minY = MathF.Min(minY, y);
                        maxY = MathF.Max(maxY, y);
                    }

                    Vector3 normalContribution = normal * area;

                    if (TryCreateSpan(
                        minY,
                        maxY,
                        heightfield.Origin.Y,
                        heightfield.CellHeight,
                        areaId: NavigationArea.Ground,
                        surfaceNormal: normalContribution,
                        isObstacle: false,
                        out HeightfieldSpan span))
                    {
                        int columnIndex = z * heightfield.Width + x;

                        buffer.Add(columnIndex, span);
                    }
                }
            }
        }


        private static int ClipTriangleToColumn(
    float ax, float ay, float az,
    float bx, float by, float bz,
    float cx, float cy, float cz,
    float minX, float maxX,
    float minZ, float maxZ,
    Span<Vector3> bufferA,
    Span<Vector3> bufferB)
        {
            bufferA[0] = new Vector3(ax, ay, az);
            bufferA[1] = new Vector3(bx, by, bz);
            bufferA[2] = new Vector3(cx, cy, cz);

            int count = 3;

            count = ClipAgainstBoundary(
                bufferA[..count], bufferB, 0, minX, true);

            count = ClipAgainstBoundary(
                bufferB[..count], bufferA, 0, maxX, false);

            count = ClipAgainstBoundary(
                bufferA[..count], bufferB, 2, minZ, true);

            count = ClipAgainstBoundary(
                bufferB[..count], bufferA, 2, maxZ, false);

            return count;
        }

        private static int ClipAgainstBoundary(
            ReadOnlySpan<Vector3> input,
            Span<Vector3> output,
            int axis,
            float boundary,
            bool keepGreater)
        {
            if (input.Length == 0)
                return 0;

            int outputCount = 0;

            Vector3 previous = input[^1];
            float previousValue = GetAxis(previous, axis);

            bool previousInside = keepGreater
                ? previousValue >= boundary
                : previousValue <= boundary;

            foreach (Vector3 current in input)
            {
                float currentValue = GetAxis(current, axis);

                bool currentInside = keepGreater
                    ? currentValue >= boundary
                    : currentValue <= boundary;

                if (previousInside != currentInside)
                {
                    float t = (boundary - previousValue) /
                              (currentValue - previousValue);

                    output[outputCount++] = Vector3.Lerp(previous, current, t);
                }

                if (currentInside)
                    output[outputCount++] = current;

                previous = current;
                previousValue = currentValue;
                previousInside = currentInside;
            }

            return outputCount;
        }

        private static float GetAxis(Vector3 value, int axis)
        {
            return axis switch
            {
                0 => value.X,
                2 => value.Z,
                _ => throw new ArgumentOutOfRangeException(nameof(axis))
            };
        }

        private static bool TryCreateSpan(
    float minY,
    float maxY,
    float originY,
    float cellHeight,
    byte areaId,
    Vector3 surfaceNormal,
    bool isObstacle,
    out HeightfieldSpan span)
        {
            span = default;

            float minVoxel = (minY - originY) / cellHeight;
            float maxVoxel = (maxY - originY) / cellHeight;

            // Объект полностью находится ниже Heightfield.
            if (isObstacle ? maxVoxel <= 0f : maxVoxel < 0f)
                return false;

            // Обрезаем нижнюю границу по Origin.Y.
            minVoxel = MathF.Max(0f, minVoxel);

            int min = (int)MathF.Floor(minVoxel + 0.00001f);
            int max = (int)MathF.Ceiling(maxVoxel - 0.00001f);

            // Гарантируем хотя бы один вертикальный воксель.
            if (max <= min)
                max = min + 1;

            if (max > ushort.MaxValue)
                throw new InvalidOperationException(
                    "Heightfield vertical range exceeds ushort capacity.");

            span = new HeightfieldSpan
            {
                Min = (ushort)min,
                Max = (ushort)max,
                AreaId = areaId,
                SurfaceNormal = surfaceNormal
            };

            return true;
        }

        private static float CalculateOriginY(
            NavigationChunkData chunk,
            float cellHeight)
        {
            ReadOnlySpan<float> heights = chunk.HeightMap.Span;

            float minY = float.MaxValue;

            foreach (float height in heights)
            {
                minY = MathF.Min(minY, height);
            }

            return MathF.Floor(minY / cellHeight) * cellHeight;
        }

        private static float CalculateProjectedArea(
    ReadOnlySpan<Vector3> polygon,
    int count)
        {
            float twiceArea = 0f;

            for (int i = 0; i < count; i++)
            {
                Vector3 current = polygon[i];
                Vector3 next = polygon[(i + 1) % count];

                twiceArea += current.X * next.Z - next.X * current.Z;
            }

            return MathF.Abs(twiceArea) * 0.5f;
        }

        private static void RentMemmory(Heightfield result, NavigationChunkData chunk, VoxelizationSettings voxelizationSettings)
        {
            float worldSize = chunk.Size;

            int width = (int)MathF.Ceiling(worldSize / voxelizationSettings.CellSize);
            int depth = width;

            int columnCount = width * depth;

            HeightfieldColumn[] columns = ArrayPool<HeightfieldColumn>.Shared.Rent(columnCount);

            Array.Clear(columns, 0, columnCount);

            result.Columns = columns;
            result.Width = width;
            result.Depth = depth;
            result.CellSize = voxelizationSettings.CellSize;
        }
    }
}
