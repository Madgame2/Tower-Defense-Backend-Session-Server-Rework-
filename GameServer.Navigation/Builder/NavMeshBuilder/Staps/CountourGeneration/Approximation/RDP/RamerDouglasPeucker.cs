using System;
using System.Buffers;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Approximation.RDP
{
    internal static class RamerDouglasPeucker
    {
        public static int SimplifyOpen(
            ReadOnlySpan<Vector3> points,
            float epsilon,
            Span<int> resultIndices)
        {
            ValidateArguments(points, epsilon, resultIndices);

            return SimplifyOpenInternal(
                points,
                epsilon,
                resultIndices);
        }

        public static int SimplifyClosed(
            ReadOnlySpan<Vector3> points,
            float epsilon,
            Span<int> resultIndices)
        {
            ValidateArguments(points, epsilon, resultIndices);

            int count = points.Length;

            if (count <= 3)
            {
                for (int i = 0; i < count; i++)
                    resultIndices[i] = i;

                return count;
            }

            // Ищем вершину, наиболее удалённую
            // от начальной вершины.
            //
            // Она будет второй опорной точкой,
            // на которой разделим замкнутый контур.

            int farthestIndex = 1;
            float maxDistanceSquared = 0f;

            Vector3 anchor = points[0];

            for (int i = 1; i < count; i++)
            {
                float distanceSquared =
                    Vector3.DistanceSquared(anchor, points[i]);

                if (distanceSquared > maxDistanceSquared)
                {
                    maxDistanceSquared = distanceSquared;
                    farthestIndex = i;
                }
            }

            // Две открытые последовательности:
            //
            // Arc A: 0 -> farthest
            // Arc B: farthest -> 0

            int arcACount = farthestIndex + 1;
            int arcBCount = count - farthestIndex + 1;

            Vector3[] arcA =
                ArrayPool<Vector3>.Shared.Rent(arcACount);

            Vector3[] arcB =
                ArrayPool<Vector3>.Shared.Rent(arcBCount);

            int[] simplifiedA =
                ArrayPool<int>.Shared.Rent(arcACount);

            int[] simplifiedB =
                ArrayPool<int>.Shared.Rent(arcBCount);

            try
            {
                // Первая половина.
                for (int i = 0; i < arcACount; i++)
                    arcA[i] = points[i];

                // Вторая половина, с замыканием.
                for (int i = 0; i < arcBCount; i++)
                {
                    int sourceIndex = (farthestIndex + i) % count;

                    arcB[i] = points[sourceIndex];
                }

                int countA = SimplifyOpenInternal(
                    arcA.AsSpan(0, arcACount),
                    epsilon,
                    simplifiedA);

                int countB = SimplifyOpenInternal(
                    arcB.AsSpan(0, arcBCount),
                    epsilon,
                    simplifiedB);

                int resultCount = 0;

                // Записываем первую половину целиком.
                for (int i = 0; i < countA; i++)
                {
                    resultIndices[resultCount++] = simplifiedA[i];
                }

                // У второй половины пропускаем:
                // 1. Первую точку (farthest).
                // 2. Последнюю точку (0).
                //
                // Они уже присутствуют в первой половине.

                for (int i = 1; i < countB - 1; i++)
                {
                    int sourceIndex =
                        (farthestIndex + simplifiedB[i]) % count;

                    resultIndices[resultCount++] = sourceIndex;
                }

                // Не допускаем вырожденный замкнутый контур.
                if (resultCount < 3)
                {
                    for (int i = 0; i < count; i++)
                        resultIndices[i] = i;

                    return count;
                }

                return resultCount;
            }
            finally
            {
                ArrayPool<Vector3>.Shared.Return(arcA);
                ArrayPool<Vector3>.Shared.Return(arcB);

                ArrayPool<int>.Shared.Return(simplifiedA);
                ArrayPool<int>.Shared.Return(simplifiedB);
            }
        }

        private static int SimplifyOpenInternal(
            ReadOnlySpan<Vector3> points,
            float epsilon,
            Span<int> resultIndices)
        {
            int count = points.Length;

            if (count <= 2)
            {
                for (int i = 0; i < count; i++)
                    resultIndices[i] = i;

                return count;
            }

            byte[] keep =
                ArrayPool<byte>.Shared.Rent(count);

            int[] stack =
                ArrayPool<int>.Shared.Rent(checked(count * 2));

            try
            {
                Array.Clear(keep, 0, count);

                keep[0] = 1;
                keep[count - 1] = 1;

                float epsilonSquared = epsilon * epsilon;

                int stackCount = 0;

                // Стек хранит пары Start / End.
                stack[stackCount++] = 0;
                stack[stackCount++] = count - 1;

                while (stackCount > 0)
                {
                    int end = stack[--stackCount];
                    int start = stack[--stackCount];

                    Vector3 a = points[start];
                    Vector3 b = points[end];

                    int farthestIndex = -1;
                    float maxDistanceSquared = epsilonSquared;

                    for (int i = start + 1; i < end; i++)
                    {
                        float distanceSquared =
                            DistanceSquaredToSegment(
                                points[i],
                                a,
                                b);

                        if (distanceSquared > maxDistanceSquared)
                        {
                            maxDistanceSquared = distanceSquared;
                            farthestIndex = i;
                        }
                    }

                    if (farthestIndex < 0)
                        continue;

                    keep[farthestIndex] = 1;

                    // Разделяем исходный отрезок.
                    stack[stackCount++] = start;
                    stack[stackCount++] = farthestIndex;

                    stack[stackCount++] = farthestIndex;
                    stack[stackCount++] = end;
                }

                int resultCount = 0;

                // Восстанавливаем исходный порядок.
                for (int i = 0; i < count; i++)
                {
                    if (keep[i] != 0)
                        resultIndices[resultCount++] = i;
                }

                return resultCount;
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(keep);
                ArrayPool<int>.Shared.Return(stack);
            }
        }

        public static float CalculateMeanDeviationOpen(
            ReadOnlySpan<Vector3> points)
        {
            if (points.Length <= 2)
                return 0f;

            Vector3 start = points[0];
            Vector3 end = points[^1];

            float sum = 0f;

            for (int i = 1; i < points.Length - 1; i++)
            {
                float distanceSquared =
                    DistanceSquaredToSegment(
                        points[i],
                        start,
                        end);

                sum += MathF.Sqrt(distanceSquared);
            }

            return sum / (points.Length - 2);
        }

        public static float CalculateMeanDeviationClosed(
            ReadOnlySpan<Vector3> points)
        {
            if (points.Length <= 3)
                return 0f;

            Vector3 start = points[0];

            int farthestIndex = 1;
            float maxDistanceSquared = 0f;

            for (int i = 1; i < points.Length; i++)
            {
                float distanceSquared =
                    Vector3.DistanceSquared(start, points[i]);

                if (distanceSquared > maxDistanceSquared)
                {
                    maxDistanceSquared = distanceSquared;
                    farthestIndex = i;
                }
            }

            Vector3 end = points[farthestIndex];

            float sum = 0f;

            for (int i = 0; i < points.Length; i++)
            {
                sum += MathF.Sqrt(
                    DistanceSquaredToSegment(
                        points[i],
                        start,
                        end));
            }

            return sum / points.Length;
        }

        private static float DistanceSquaredToSegment(
            Vector3 point,
            Vector3 start,
            Vector3 end)
        {
            Vector3 direction = end - start;

            float lengthSquared = direction.LengthSquared();

            if (lengthSquared <= 0.00000001f)
                return Vector3.DistanceSquared(point, start);

            float t = Vector3.Dot(
                point - start,
                direction) / lengthSquared;

            t = Math.Clamp(t, 0f, 1f);

            Vector3 closest = start + direction * t;

            return Vector3.DistanceSquared(point, closest);
        }

        private static void ValidateArguments(
            ReadOnlySpan<Vector3> points,
            float epsilon,
            Span<int> resultIndices)
        {
            if (!float.IsFinite(epsilon) || epsilon < 0f)
                throw new ArgumentOutOfRangeException(nameof(epsilon));

            if (resultIndices.Length < points.Length)
                throw new ArgumentException(
                    "Result buffer is too small.",
                    nameof(resultIndices));
        }
    }
}
