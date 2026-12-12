using GameServer.Domain.Services.Navigation.Models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Treangulate.Models;
using GameServer.Navigation.Core.Tiles.Meta;
using GameServer.Navigation.NavigationMesh.Data;
using GameServer.Navigation.NavigationMesh.Indexes;
using GameServer.Navigation.NavigationMesh.Query;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.NavigationMesh
{
    public sealed class NavMesh : IDisposable
    {
        private const byte InvalidEdgeIndex = byte.MaxValue;


        private const int EdgesPerTriangle = 3;

        private NavMeshData _navData;

        // Для каждого ребра хранится закодированное ребро соседа:
        //
        // neighborRef = neighborTriangleIndex * 3 + neighborEdgeIndex
        //
        // -1 означает, что соседнего треугольника нет.
        private int[] _edgeNeighborOffsets;
        private int[] _edgeNeighborReferences;

        private NavMeshData Data =>
            _navData ?? throw new ObjectDisposedException(nameof(NavMesh));

        public bool IsDisposed => _navData == null;

        public int VertexCount => Data.VertexCount;
        public int TriangleCount => Data.TriangleCount;
        public int RegionCount => Data.RegionCount;
        public int ConnectionCount => Data.ConnectionCount;

        private TriangleSpatialIndex _triangleSpatialIndex;

        internal TriangleSpatialIndex TriangleIndex { get => _triangleSpatialIndex; }

        public NavMesh(NavMeshData navData) : this(navData, buildTriangleIndex: true)

        {
        }

        internal NavMesh(NavMeshData navData,bool buildTriangleIndex)
        {
            ArgumentNullException.ThrowIfNull(navData);

            ValidateData(navData);

            BuildEdgeNeighborIndex(
                navData,
                out int[] edgeNeighborOffsets,
                out int[] edgeNeighborReferences);

            TriangleSpatialIndex spatialIndex = null;

            try
            {
                if (buildTriangleIndex)
                {
                    spatialIndex = new TriangleSpatialIndex(navData);
                }

                _navData = navData;

                _edgeNeighborOffsets = edgeNeighborOffsets;
                _edgeNeighborReferences = edgeNeighborReferences;

                _triangleSpatialIndex = spatialIndex;
            }
            catch
            {
                spatialIndex?.Dispose();

                ReturnBuffer(edgeNeighborOffsets);
                ReturnBuffer(edgeNeighborReferences);

                throw;
            }
        }

        // =====================================================
        // Vertices
        // =====================================================

        public Vector3 GetVertexPosition(int vertexIndex)
        {
            NavMeshData data = Data;

            ValidateIndex(
                vertexIndex,
                data.VertexCount,
                nameof(vertexIndex));

            return data.Vertices[vertexIndex].Position;
        }


        // =====================================================
        // Triangles
        // =====================================================

        public NavMeshTriangle GetTriangle(int triangleIndex)
        {
            NavMeshData data = Data;

            ValidateIndex(
                triangleIndex,
                data.TriangleCount,
                nameof(triangleIndex));

            return data.Triangles[triangleIndex];
        }


        public void GetTriangleVertexIndices(
            int triangleIndex,
            out int a,
            out int b,
            out int c)
        {
            NavMeshTriangle triangle = GetTriangle(triangleIndex);

            a = triangle.A;
            b = triangle.B;
            c = triangle.C;
        }


        public void GetTriangleVertices(
            int triangleIndex,
            out Vector3 a,
            out Vector3 b,
            out Vector3 c)
        {
            NavMeshData data = Data;

            NavMeshTriangle triangle = GetTriangle(triangleIndex);

            a = data.Vertices[triangle.A].Position;
            b = data.Vertices[triangle.B].Position;
            c = data.Vertices[triangle.C].Position;
        }


        public Vector3 GetTriangleCenter(int triangleIndex)
        {
            GetTriangleVertices(
                triangleIndex,
                out Vector3 a,
                out Vector3 b,
                out Vector3 c);

            return (a + b + c) / 3f;
        }


        public Vector3 GetTriangleNormal(int triangleIndex)
        {
            GetTriangleVertices(
                triangleIndex,
                out Vector3 a,
                out Vector3 b,
                out Vector3 c);

            Vector3 normal = Vector3.Cross(
                b - a,
                c - a);

            // В нашей системе координат треугольники
            // имеют clockwise winding в XZ.
            // Поэтому переворачиваем нормаль вверх.
            if (normal.Y < 0f)
                normal = -normal;

            float lengthSquared = normal.LengthSquared();

            if (lengthSquared <= 1e-12f)
                return Vector3.Zero;

            return normal / MathF.Sqrt(lengthSquared);
        }


        public float GetTriangleArea(int triangleIndex)
        {
            GetTriangleVertices(
                triangleIndex,
                out Vector3 a,
                out Vector3 b,
                out Vector3 c);

            return Vector3.Cross(
                b - a,
                c - a).Length() * 0.5f;
        }


        // =====================================================
        // Triangle regions
        // =====================================================

        public NavMeshRegionRange GetRegion(int regionIndex)
        {
            NavMeshData data = Data;

            ValidateIndex(
                regionIndex,
                data.RegionCount,
                nameof(regionIndex));

            return data.Regions[regionIndex];
        }


        public int GetTriangleRegionId(int triangleIndex)
        {
            NavMeshData data = Data;

            ValidateIndex(
                triangleIndex,
                data.TriangleCount,
                nameof(triangleIndex));

            // Regions расположены по возрастанию FirstTriangle.
            // Поэтому для поиска достаточно бинарного поиска.

            int left = 0;
            int right = data.RegionCount - 1;

            while (left <= right)
            {
                int middle = left + ((right - left) >> 1);

                NavMeshRegionRange region =
                    data.Regions[middle];

                int regionEnd =
                    region.FirstTriangle + region.TriangleCount;

                if (triangleIndex < region.FirstTriangle)
                {
                    right = middle - 1;
                }
                else if (triangleIndex >= regionEnd)
                {
                    left = middle + 1;
                }
                else
                {
                    return region.RegionId;
                }
            }

            return -1;
        }


        // =====================================================
        // Triangle edges
        // =====================================================

        public void GetBoundaryEdges(Span<NavMeshBoundaryEdge> result, out int count)
        {
            count = 0;

            for (int triangleIndex = 0; triangleIndex < TriangleCount; triangleIndex++)
            {
                for (int edgeIndex = 0; edgeIndex < EdgesPerTriangle; edgeIndex++)
                {
                    if (GetNeighborCount(triangleIndex, edgeIndex) > 0)
                        continue;

                    if (count >= result.Length)
                        throw new ArgumentException("Result buffer is too small.", nameof(result));

                    GetTriangleEdge(triangleIndex, edgeIndex, out Vector3 start, out Vector3 end);

                    result[count++] = new NavMeshBoundaryEdge(triangleIndex, edgeIndex, start, end);
                }
            }
        }

        public int GetNeighborCount(
    int triangleIndex,
    int edgeIndex)
        {
            NavMeshData data = Data;

            ValidateIndex(
                triangleIndex,
                data.TriangleCount,
                nameof(triangleIndex));

            ValidateEdgeIndex(edgeIndex);

            int edgeReference =
                triangleIndex * EdgesPerTriangle + edgeIndex;

            int start = _edgeNeighborOffsets[edgeReference];
            int end = _edgeNeighborOffsets[edgeReference + 1];

            return end - start;
        }

        public void GetNeighbor(
    int triangleIndex,
    int edgeIndex,
    int neighborIndex,
    out int neighborTriangleIndex,
    out byte neighborEdgeIndex)
        {
            NavMeshData data = Data;

            ValidateIndex(
                triangleIndex,
                data.TriangleCount,
                nameof(triangleIndex));

            ValidateEdgeIndex(edgeIndex);

            int edgeReference =
                triangleIndex * EdgesPerTriangle + edgeIndex;

            int start = _edgeNeighborOffsets[edgeReference];
            int end = _edgeNeighborOffsets[edgeReference + 1];

            ValidateIndex(
                neighborIndex,
                end - start,
                nameof(neighborIndex));

            int neighborReference =
                _edgeNeighborReferences[start + neighborIndex];

            neighborTriangleIndex =
                neighborReference / EdgesPerTriangle;

            neighborEdgeIndex = checked((byte)(neighborReference % EdgesPerTriangle));
        }


        /// <summary>
        /// Получает концы ребра треугольника.
        ///
        /// 0 = A-B
        /// 1 = B-C
        /// 2 = C-A
        /// </summary>
        public void GetTriangleEdge(
            int triangleIndex,
            int edgeIndex,
            out Vector3 start,
            out Vector3 end)
        {
            NavMeshData data = Data;

            ValidateEdgeIndex(edgeIndex);

            NavMeshTriangle triangle = GetTriangle(triangleIndex);

            (int vertexA, int vertexB) =
                GetEdgeVertexIndices(triangle, edgeIndex);

            start = data.Vertices[vertexA].Position;
            end = data.Vertices[vertexB].Position;
        }


        // =====================================================
        // Triangle neighbors
        // =====================================================

        /// <summary>
        /// Получает соседний треугольник через указанное ребро.
        ///
        /// Если сосед отсутствует, возвращает false.
        /// </summary>
        public bool TryGetNeighbor(
            int triangleIndex,
            int edgeIndex,
            out int neighborTriangleIndex,
            out byte neighborEdgeIndex)
        {
            int neighborCount = GetNeighborCount(
                triangleIndex,
                edgeIndex);

            if (neighborCount == 0)
            {
                neighborTriangleIndex = -1;
                neighborEdgeIndex = InvalidEdgeIndex;

                return false;
            }

            if (neighborCount > 1)
            {
                throw new InvalidOperationException(
                    "Edge has multiple neighbors. " +
                    "Use GetNeighborCount and GetNeighbor instead.");
            }

            GetNeighbor(
                triangleIndex,
                edgeIndex,
                0,
                out neighborTriangleIndex,
                out neighborEdgeIndex);

            return true;
        }


        // =====================================================
        // Internal adjacency construction
        // =====================================================

        private static void BuildEdgeNeighborIndex(
            NavMeshData data,
            out int[] edgeNeighborOffsets,
            out int[] edgeNeighborReferences)
        {
            int edgeCount = checked(
                data.TriangleCount * EdgesPerTriangle);

            edgeNeighborOffsets = null;
            edgeNeighborReferences = null;

            int[] neighborCounts = edgeCount > 0
                ? ArrayPool<int>.Shared.Rent(edgeCount)
                : Array.Empty<int>();

            int[] offsets = null;
            int[] references = null;
            int[] writePositions = null;

            try
            {
                if (edgeCount > 0)
                {
                    Array.Clear(neighborCounts, 0, edgeCount);
                }

                // Временный список пар связанных рёбер.
                List<(int EdgeA, int EdgeB)> pairs = new();

                // Используем уникальный ключ пары,
                // чтобы не добавлять одинаковые связи повторно.
                HashSet<ulong> uniquePairs = new();

                // Поиск совпадающих геометрических рёбер.
                Dictionary<ulong, int> edgeToTriangle =
                    new(edgeCount);

                for (int triangleIndex = 0;
                     triangleIndex < data.TriangleCount;
                     triangleIndex++)
                {
                    NavMeshTriangle triangle =
                        data.Triangles[triangleIndex];

                    for (int edgeIndex = 0;
                         edgeIndex < EdgesPerTriangle;
                         edgeIndex++)
                    {
                        AddTriangleEdge(
                            triangleIndex,
                            edgeIndex,
                            triangle,
                            pairs,
                            uniquePairs,
                            edgeToTriangle);
                    }
                    //Console.WriteLine($"[NavMesh] Pair 40/1 -> 6/0 from geometry: {foundInGeometry}");
                }

                // Добавляем связи между регионами.
                // У одного ребра теперь может быть несколько Connections.
                for (int i = 0; i < data.ConnectionCount; i++)
                {
                    NavMeshTriangleConnection connection = data.Connections[i];

                    int edgeA = connection.TriangleA * EdgesPerTriangle + connection.EdgeA;
                    int edgeB = connection.TriangleB * EdgesPerTriangle + connection.EdgeB;

                    if ((edgeA == 121 && edgeB == 18) || (edgeA == 18 && edgeB == 121))
                    {
                        Console.WriteLine(
                            $"[NavMesh] Invalid pair from data.Connections: " +
                            $"Index={i}, " +
                            $"TriangleA={connection.TriangleA}, EdgeA={connection.EdgeA}, " +
                            $"TriangleB={connection.TriangleB}, EdgeB={connection.EdgeB}");
                    }

                    AddNeighborPair(edgeA, edgeB, pairs, uniquePairs);
                }

                // =============================================
                // Подсчитываем количество соседей каждого ребра
                // =============================================

                foreach (var pair in pairs)
                {
                    neighborCounts[pair.EdgeA] = checked(
                        neighborCounts[pair.EdgeA] + 1);

                    neighborCounts[pair.EdgeB] = checked(
                        neighborCounts[pair.EdgeB] + 1);
                }

                // =============================================
                // Строим offsets
                // =============================================

                offsets = ArrayPool<int>.Shared.Rent(
                    checked(edgeCount + 1));

                offsets[0] = 0;

                for (int i = 0; i < edgeCount; i++)
                {
                    offsets[i + 1] = checked(
                        offsets[i] + neighborCounts[i]);
                }

                int totalNeighborCount = offsets[edgeCount];

                // =============================================
                // Выделяем массив ссылок
                // =============================================

                references = totalNeighborCount > 0
                    ? ArrayPool<int>.Shared.Rent(totalNeighborCount)
                    : Array.Empty<int>();

                // Позиция следующей записи для каждого ребра.
                if (totalNeighborCount > 0)
                {
                    writePositions =
                        ArrayPool<int>.Shared.Rent(edgeCount);

                    Array.Copy(
                        offsets,
                        writePositions,
                        edgeCount);
                }

                // =============================================
                // Заполняем ссылки на соседей
                // =============================================

                foreach (var pair in pairs)
                {
                    references[writePositions[pair.EdgeA]++] =
                        pair.EdgeB;

                    references[writePositions[pair.EdgeB]++] =
                        pair.EdgeA;
                }

                edgeNeighborOffsets = offsets;
                edgeNeighborReferences = references;

                // Передаём владение массивами объекту NavMesh.
                offsets = null;
                references = null;
            }
            finally
            {
                ReturnBuffer(neighborCounts);
                ReturnBuffer(offsets);
                ReturnBuffer(references);
                ReturnBuffer(writePositions);
            }
        }

        private static void ReturnBuffer(int[] buffer)
        {
            if (buffer != null && buffer.Length > 0)
            {
                ArrayPool<int>.Shared.Return(buffer);
            }
        }

        private static void AddTriangleEdge(
            int triangleIndex,
            int edgeIndex,
            NavMeshTriangle triangle,
            List<(int EdgeA, int EdgeB)> pairs,
            HashSet<ulong> uniquePairs,
            Dictionary<ulong, int> edgeToTriangle)
        {
            (int vertexA, int vertexB) =
                GetEdgeVertexIndices(triangle, edgeIndex);

            int min = Math.Min(vertexA, vertexB);
            int max = Math.Max(vertexA, vertexB);

            ulong key =
                ((ulong)(uint)min << 32) |
                (uint)max;

            int currentReference =
                checked(
                    triangleIndex * EdgesPerTriangle +
                    edgeIndex);

            if (!edgeToTriangle.TryGetValue(
                    key,
                    out int previousReference))
            {
                edgeToTriangle.Add(
                    key,
                    currentReference);

                return;
            }

            // Полностью совпадающее ребро уже принадлежит
            // двум различным треугольникам.
            if (previousReference == -2)
            {
                throw new InvalidOperationException(
                    $"Non-manifold edge: vertices {min}, {max} " +
                    "belong to more than two triangles.");
            }

            int previousTriangle =
                previousReference / EdgesPerTriangle;

            if (previousTriangle == triangleIndex)
            {
                throw new InvalidOperationException(
                    $"Triangle {triangleIndex} contains a duplicated edge.");
            }

            AddNeighborPair(
                previousReference,
                currentReference,
                pairs,
                uniquePairs);

            edgeToTriangle[key] = -2;
        }

        private static void AddNeighborPair(
    int edgeA,
    int edgeB,
    List<(int EdgeA, int EdgeB)> pairs,
    HashSet<ulong> uniquePairs)
        {
            if (edgeA == edgeB)
            {
                throw new InvalidOperationException(
                    "A triangle edge cannot be connected to itself.");
            }

            int min = Math.Min(edgeA, edgeB);
            int max = Math.Max(edgeA, edgeB);

            ulong key =
                ((ulong)(uint)min << 32) |
                (uint)max;

            if (!uniquePairs.Add(key))
                return;

            pairs.Add((edgeA, edgeB));
        }


        public NavMeshTriangleConnection GetConnection(int index)
        {
            NavMeshData data = Data;

            ValidateIndex(
                index,
                data.ConnectionCount,
                nameof(index));

            return data.Connections[index];
        }
        private static void ConnectEdges(
            int[] neighbors,
            int edgeA,
            int edgeB)
        {
            if (edgeA == edgeB)
            {
                throw new InvalidOperationException(
                    "A triangle edge cannot be connected to itself.");
            }

            int existingA = neighbors[edgeA];
            int existingB = neighbors[edgeB];

            if ((existingA != -1 && existingA != edgeB) ||
                (existingB != -1 && existingB != edgeA))
            {
                throw new InvalidOperationException(
                    "Triangle edge already has another neighbor.");
            }

            // Делаем связь двусторонней.
            neighbors[edgeA] = edgeB;
            neighbors[edgeB] = edgeA;
        }


        private static (int A, int B) GetEdgeVertexIndices(
            NavMeshTriangle triangle,
            int edgeIndex)
        {
            return edgeIndex switch
            {
                0 => (triangle.A, triangle.B),
                1 => (triangle.B, triangle.C),
                2 => (triangle.C, triangle.A),

                _ => throw new ArgumentOutOfRangeException(
                    nameof(edgeIndex))
            };
        }


        // =====================================================
        // Validation
        // =====================================================

        private static void ValidateData(NavMeshData data)
        {
            if (data.VertexCount < 0 ||
                data.TriangleCount < 0 ||
                data.RegionCount < 0 ||
                data.ConnectionCount < 0)
            {
                throw new ArgumentException(
                    "NavMeshData contains negative counts.",
                    nameof(data));
            }

            ValidateBuffer(
                data.Vertices,
                data.VertexCount,
                nameof(data.Vertices));

            ValidateBuffer(
                data.Triangles,
                data.TriangleCount,
                nameof(data.Triangles));

            ValidateBuffer(
                data.Regions,
                data.RegionCount,
                nameof(data.Regions));

            ValidateBuffer(
                data.Connections,
                data.ConnectionCount,
                nameof(data.Connections));

            // Проверяем индексы вершин.
            for (int i = 0; i < data.TriangleCount; i++)
            {
                NavMeshTriangle triangle =
                    data.Triangles[i];

                ValidateIndex(
                    triangle.A,
                    data.VertexCount,
                    $"Triangles[{i}].A");

                ValidateIndex(
                    triangle.B,
                    data.VertexCount,
                    $"Triangles[{i}].B");

                ValidateIndex(
                    triangle.C,
                    data.VertexCount,
                    $"Triangles[{i}].C");
            }

            // Проверяем диапазоны регионов.
            int previousEnd = 0;

            for (int i = 0; i < data.RegionCount; i++)
            {
                NavMeshRegionRange region =
                    data.Regions[i];

                if (region.FirstTriangle < previousEnd ||
                    region.TriangleCount < 0 ||
                    region.FirstTriangle < 0 ||
                    region.FirstTriangle >
                        data.TriangleCount - region.TriangleCount)
                {
                    throw new ArgumentException(
                        $"Invalid triangle range for region {i}.",
                        nameof(data));
                }

                previousEnd =
                    region.FirstTriangle + region.TriangleCount;
            }

            // Проверяем межрегиональные связи.
            for (int i = 0; i < data.ConnectionCount; i++)
            {
                NavMeshTriangleConnection connection =
                    data.Connections[i];

                ValidateIndex(
                    connection.TriangleA,
                    data.TriangleCount,
                    $"Connections[{i}].TriangleA");

                ValidateIndex(
                    connection.TriangleB,
                    data.TriangleCount,
                    $"Connections[{i}].TriangleB");

                ValidateEdgeIndex(connection.EdgeA);
                ValidateEdgeIndex(connection.EdgeB);

                if (connection.TriangleA == connection.TriangleB)
                {
                    throw new ArgumentException(
                        $"Connection {i} references the same triangle.");
                }
            }
        }


        private static void ValidateBuffer<T>(
            T[] buffer,
            int count,
            string name)
        {
            if (count > 0 &&
                (buffer == null || buffer.Length < count))
            {
                throw new ArgumentException(
                    $"{name} is smaller than its declared count.");
            }
        }


        private static void ValidateIndex(
            int index,
            int count,
            string name)
        {
            if ((uint)index >= (uint)count)
            {
                throw new ArgumentOutOfRangeException(
                    name,
                    $"Index {index} is outside the valid range [0, {count}).");
            }
        }


        private static void ValidateEdgeIndex(int edgeIndex)
        {
            if ((uint)edgeIndex >= EdgesPerTriangle)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(edgeIndex));
            }
        }


        // =====================================================
        // Dispose
        // =====================================================

        public void Dispose()
        {
            NavMeshData data = _navData;

            if (data == null)
                return;

            _navData = null;

            int[] offsets = _edgeNeighborOffsets;
            int[] references = _edgeNeighborReferences;

            _edgeNeighborOffsets = null;
            _edgeNeighborReferences = null;

            try
            {
                data.Dispose();
                _triangleSpatialIndex?.Dispose();
            }
            finally
            {
                ReturnBuffer(offsets);
                ReturnBuffer(references);
            }
        }
    }
}
