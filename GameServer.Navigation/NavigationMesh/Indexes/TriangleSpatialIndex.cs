using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Treangulate.Models;
using GameServer.Navigation.NavigationMesh.Data;
using GameServer.Navigation.NavigationMesh.Indexes.Model;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.NavigationMesh.Indexes
{
    internal class TriangleSpatialIndex
    {
        private const int LeafTriangleCapacity = 4;

        private const float BoundsEpsilon = 1e-5f;

        private BvhNode[] _nodes;
        private int[] _triangleIndices;

        private int _nodeCount;
        private int _triangleCount;

        public int NodeCount => _nodeCount;
        public int TriangleCount => _triangleCount;

        public TriangleSpatialIndex(NavMeshData navData)
        {
            ArgumentNullException.ThrowIfNull(navData);

            Build(navData);
        }

        private void Build(NavMeshData navData)
        {
            int triangleCount = navData.TriangleCount;

            if (triangleCount < 0)
            {
                throw new ArgumentException(
                    "Triangle count cannot be negative.",
                    nameof(navData));
            }

            if (triangleCount == 0)
            {
                _nodes = Array.Empty<BvhNode>();
                _triangleIndices = Array.Empty<int>();

                return;
            }

            BvhNode[] nodes = null;
            int[] triangleIndices = null;

            float[] centroidX = null;
            float[] centroidZ = null;

            try
            {
                // Максимальное количество узлов
                // бинарного дерева при одном треугольнике в листе.
                int maxNodeCount = checked(
                    triangleCount * 2 - 1);

                nodes = ArrayPool<BvhNode>.Shared.Rent(
                    maxNodeCount);

                triangleIndices = ArrayPool<int>.Shared.Rent(
                    triangleCount);

                centroidX = ArrayPool<float>.Shared.Rent(
                    triangleCount);

                centroidZ = ArrayPool<float>.Shared.Rent(
                    triangleCount);

                // =============================================
                // Инициализация индексов и центроидов
                // =============================================

                for (int i = 0; i < triangleCount; i++)
                {
                    NavMeshTriangle triangle =
                        navData.Triangles[i];

                    Vector3 a =
                        navData.Vertices[triangle.A].Position;

                    Vector3 b =
                        navData.Vertices[triangle.B].Position;

                    Vector3 c =
                        navData.Vertices[triangle.C].Position;

                    // Индексы треугольников первоначально
                    // располагаются в исходном порядке.
                    triangleIndices[i] = i;

                    // Центроид треугольника используется
                    // для пространственного разделения BVH.
                    centroidX[i] =
                        (a.X + b.X + c.X) / 3f;

                    centroidZ[i] =
                        (a.Z + b.Z + c.Z) / 3f;
                }

                // Передаём временные массивы в поля,
                // чтобы рекурсивное построение могло
                // записывать в них узлы.
                _nodes = nodes;
                _triangleIndices = triangleIndices;

                _nodeCount = 0;

                // =============================================
                // Построение дерева
                // =============================================

                BuildNode(
                    navData,
                    0,
                    triangleCount,
                    centroidX,
                    centroidZ);

                _triangleCount = triangleCount;

                // Передаём владение массивами объекту.
                nodes = null;
                triangleIndices = null;
            }
            catch
            {
                _nodes = null;
                _triangleIndices = null;

                _nodeCount = 0;
                _triangleCount = 0;

                ReturnBuffer(nodes);
                ReturnBuffer(triangleIndices);

                throw;
            }
            finally
            {
                ReturnBuffer(centroidX);
                ReturnBuffer(centroidZ);
            }
        }

        private int BuildNode(
        NavMeshData navData,
        int firstTriangle,
        int triangleCount,
        float[] centroidX,
        float[] centroidZ)
        {
            int nodeIndex = _nodeCount++;

            // Рассчитываем границы текущего узла.
            BvhNode bounds = CalculateBounds(
                navData,
                firstTriangle,
                triangleCount,
                centroidX,
                centroidZ,
                out float minCentroidX,
                out float minCentroidZ,
                out float maxCentroidX,
                out float maxCentroidZ);

            // =============================================
            // Leaf
            // =============================================

            if (triangleCount <= LeafTriangleCapacity)
            {
                _nodes[nodeIndex] = new BvhNode(
                    bounds.MinX,
                    bounds.MinZ,
                    bounds.MaxX,
                    bounds.MaxZ,
                    -1,
                    -1,
                    firstTriangle,
                    triangleCount);

                return nodeIndex;
            }

            // =============================================
            // Выбираем ось разделения
            // =============================================

            float centroidExtentX =
                maxCentroidX - minCentroidX;

            float centroidExtentZ =
                maxCentroidZ - minCentroidZ;

            bool splitAlongX;

            if (centroidExtentX == centroidExtentZ)
            {
                // Если центроиды совпадают,
                // выбираем ось по размерам самого AABB.
                splitAlongX =
                    bounds.MaxX - bounds.MinX >=
                    bounds.MaxZ - bounds.MinZ;
            }
            else
            {
                splitAlongX =
                    centroidExtentX > centroidExtentZ;
            }

            // =============================================
            // Разделение по медиане
            // =============================================

            int middle = firstTriangle +
                         triangleCount / 2;

            SelectMedian(
                firstTriangle,
                firstTriangle + triangleCount,
                middle,
                splitAlongX,
                centroidX,
                centroidZ);

            int leftTriangleCount =
                middle - firstTriangle;

            int rightTriangleCount =
                triangleCount - leftTriangleCount;

            // =============================================
            // Рекурсивное построение детей
            // =============================================

            int leftChild = BuildNode(
                navData,
                firstTriangle,
                leftTriangleCount,
                centroidX,
                centroidZ);

            int rightChild = BuildNode(
                navData,
                middle,
                rightTriangleCount,
                centroidX,
                centroidZ);

            // =============================================
            // Internal node
            // =============================================

            _nodes[nodeIndex] = new BvhNode(
                bounds.MinX,
                bounds.MinZ,
                bounds.MaxX,
                bounds.MaxZ,
                leftChild,
                rightChild,
                -1,
                0);

            return nodeIndex;
        }


        // =====================================================
        // Bounds calculation
        // =====================================================

        private BvhNode CalculateBounds(
            NavMeshData navData,
            int firstTriangle,
            int triangleCount,
            float[] centroidX,
            float[] centroidZ,
            out float minCentroidX,
            out float minCentroidZ,
            out float maxCentroidX,
            out float maxCentroidZ)
        {
            float minX = float.PositiveInfinity;
            float minZ = float.PositiveInfinity;

            float maxX = float.NegativeInfinity;
            float maxZ = float.NegativeInfinity;

            minCentroidX = float.PositiveInfinity;
            minCentroidZ = float.PositiveInfinity;

            maxCentroidX = float.NegativeInfinity;
            maxCentroidZ = float.NegativeInfinity;

            int end = firstTriangle + triangleCount;

            for (int i = firstTriangle; i < end; i++)
            {
                int triangleIndex =
                    _triangleIndices[i];

                NavMeshTriangle triangle =
                    navData.Triangles[triangleIndex];

                Vector3 a =
                    navData.Vertices[triangle.A].Position;

                Vector3 b =
                    navData.Vertices[triangle.B].Position;

                Vector3 c =
                    navData.Vertices[triangle.C].Position;

                // Геометрические границы треугольника.
                minX = MathF.Min(
                    minX,
                    MathF.Min(a.X, MathF.Min(b.X, c.X)));

                minZ = MathF.Min(
                    minZ,
                    MathF.Min(a.Z, MathF.Min(b.Z, c.Z)));

                maxX = MathF.Max(
                    maxX,
                    MathF.Max(a.X, MathF.Max(b.X, c.X)));

                maxZ = MathF.Max(
                    maxZ,
                    MathF.Max(a.Z, MathF.Max(b.Z, c.Z)));

                // Границы центроидов.
                float cx = centroidX[triangleIndex];
                float cz = centroidZ[triangleIndex];

                minCentroidX = MathF.Min(minCentroidX, cx);
                minCentroidZ = MathF.Min(minCentroidZ, cz);

                maxCentroidX = MathF.Max(maxCentroidX, cx);
                maxCentroidZ = MathF.Max(maxCentroidZ, cz);
            }

            return new BvhNode(
                minX,
                minZ,
                maxX,
                maxZ,
                -1,
                -1,
                firstTriangle,
                triangleCount);
        }


        // =====================================================
        // Median selection
        // =====================================================

        private void SelectMedian(
            int start,
            int end,
            int median,
            bool splitAlongX,
            float[] centroidX,
            float[] centroidZ)
        {
            int left = start;
            int right = end - 1;

            while (left < right)
            {
                int middle = left +
                             ((right - left) >> 1);

                int pivotPosition = MedianOfThree(
                    left,
                    middle,
                    right,
                    splitAlongX,
                    centroidX,
                    centroidZ);

                int pivotTriangle =
                    _triangleIndices[pivotPosition];

                Swap(
                    _triangleIndices,
                    pivotPosition,
                    right);

                int store = left;

                for (int i = left; i < right; i++)
                {
                    int currentTriangle =
                        _triangleIndices[i];

                    if (CompareTriangles(
                            currentTriangle,
                            pivotTriangle,
                            splitAlongX,
                            centroidX,
                            centroidZ) < 0)
                    {
                        Swap(
                            _triangleIndices,
                            i,
                            store);

                        store++;
                    }
                }

                Swap(
                    _triangleIndices,
                    store,
                    right);

                if (store == median)
                    return;

                if (store < median)
                    left = store + 1;
                else
                    right = store - 1;
            }
        }


        private int MedianOfThree(
            int first,
            int middle,
            int last,
            bool splitAlongX,
            float[] centroidX,
            float[] centroidZ)
        {
            int a = _triangleIndices[first];
            int b = _triangleIndices[middle];
            int c = _triangleIndices[last];

            if (CompareTriangles(
                    a, b,
                    splitAlongX,
                    centroidX,
                    centroidZ) <= 0)
            {
                if (CompareTriangles(
                        b, c,
                        splitAlongX,
                        centroidX,
                        centroidZ) <= 0)
                {
                    return middle;
                }

                return CompareTriangles(
                    a, c,
                    splitAlongX,
                    centroidX,
                    centroidZ) <= 0
                        ? last
                        : first;
            }

            if (CompareTriangles(
                    a, c,
                    splitAlongX,
                    centroidX,
                    centroidZ) <= 0)
            {
                return first;
            }

            return CompareTriangles(
                b, c,
                splitAlongX,
                centroidX,
                centroidZ) <= 0
                    ? last
                    : middle;
        }


        private static int CompareTriangles(
            int triangleA,
            int triangleB,
            bool splitAlongX,
            float[] centroidX,
            float[] centroidZ)
        {
            float valueA = splitAlongX
                ? centroidX[triangleA]
                : centroidZ[triangleA];

            float valueB = splitAlongX
                ? centroidX[triangleB]
                : centroidZ[triangleB];

            int comparison = valueA.CompareTo(valueB);

            // При совпадении центроидов используем индекс
            // треугольника для детерминированного порядка.
            return comparison != 0
                ? comparison
                : triangleA.CompareTo(triangleB);
        }


        private static void Swap(
            int[] values,
            int indexA,
            int indexB)
        {
            if (indexA == indexB)
                return;

            (values[indexA], values[indexB]) =
                (values[indexB], values[indexA]);
        }


        // =====================================================
        // Point query
        // =====================================================

        /// <summary>
        /// Возвращает индексы треугольников,
        /// находящихся в листьях BVH, AABB которых
        /// содержит указанную точку.
        ///
        /// Возвращаемое значение — общее количество кандидатов.
        /// Если оно больше results.Length, массив назначения
        /// недостаточен. В него будут записаны первые
        /// results.Length кандидатов.
        /// </summary>
        public int QueryPointCandidates(
            Vector2 position,
            Span<int> results)
        {
            if (_nodes == null)
            {
                throw new ObjectDisposedException(
                    nameof(TriangleSpatialIndex));
            }

            if (_nodeCount == 0)
                return 0;

            int resultCount = 0;

            QueryNode(
                0,
                position,
                results,
                ref resultCount);

            return resultCount;
        }


        private void QueryNode(
            int nodeIndex,
            Vector2 position,
            Span<int> results,
            ref int resultCount)
        {
            BvhNode node = _nodes[nodeIndex];

            // Отсекаем всю ветку, если точка
            // находится за пределами её AABB.
            if (!node.Contains(position, BoundsEpsilon))
                return;

            if (node.IsLeaf)
            {
                int end =
                    node.FirstTriangle + node.TriangleCount;

                for (int i = node.FirstTriangle; i < end; i++)
                {
                    if (resultCount < results.Length)
                    {
                        results[resultCount] =
                            _triangleIndices[i];
                    }

                    resultCount++;
                }

                return;
            }

            QueryNode(
                node.LeftChild,
                position,
                results,
                ref resultCount);

            QueryNode(
                node.RightChild,
                position,
                results,
                ref resultCount);
        }


        // =====================================================
        // Dispose
        // =====================================================

        public void Dispose()
        {
            BvhNode[] nodes = _nodes;
            int[] triangleIndices = _triangleIndices;

            _nodes = null;
            _triangleIndices = null;

            _nodeCount = 0;
            _triangleCount = 0;

            ReturnBuffer(nodes);
            ReturnBuffer(triangleIndices);
        }


        private static void ReturnBuffer<T>(T[] buffer)
        {
            if (buffer != null && buffer.Length > 0)
            {
                ArrayPool<T>.Shared.Return(buffer);
            }
        }
    }
}
