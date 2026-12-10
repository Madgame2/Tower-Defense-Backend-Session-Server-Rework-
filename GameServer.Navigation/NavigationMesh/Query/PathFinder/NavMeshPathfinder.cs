using GameServer.Navigation.NavigationMesh.Query.PathFinder.Model;
using System;
using System.Buffers;
using System.Collections;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using static GameServer.Navigation.NavigationMesh.Query.PathFinder.Model.NavMeshPathCorridor;

namespace GameServer.Navigation.NavigationMesh.Query.PathFinder
{
    internal sealed class NavMeshPathfinder
    {
        private readonly NavMesh _navMesh;

        public NavMeshPathfinder(NavMesh navMesh)
        {
            _navMesh = navMesh ?? throw new ArgumentNullException(nameof(navMesh));
        }

        public bool TryCalculatePathCost(int startTriangleIndex, int goalTriangleIndex, Vector3 startPosition, Vector3 goalPosition, out float cost)
        {
            return TrySearch(startTriangleIndex, goalTriangleIndex, startPosition, goalPosition, false, out _, out cost);
        }

        public bool TryFindPath(int startTriangleIndex, int goalTriangleIndex, Vector3 startPosition, Vector3 goalPosition, out NavMeshPathCorridor corridor)
        {
            return TrySearch(startTriangleIndex, goalTriangleIndex, startPosition, goalPosition, true, out corridor, out _);
        }

        // =============================================================
        // Раскрытие всех связей текущего треугольника
        // =============================================================

        private bool TrySearch(int startTriangleIndex, int goalTriangleIndex, Vector3 startPosition, Vector3 goalPosition, bool reconstructCorridor, out NavMeshPathCorridor corridor, out float cost)
        {
            corridor = null;
            cost = float.PositiveInfinity;

            int triangleCount = _navMesh.TriangleCount;

            if ((uint)startTriangleIndex >= (uint)triangleCount)
                throw new ArgumentOutOfRangeException(nameof(startTriangleIndex));

            if ((uint)goalTriangleIndex >= (uint)triangleCount)
                throw new ArgumentOutOfRangeException(nameof(goalTriangleIndex));

            if (!IsFinite(startPosition) || !IsFinite(goalPosition))
                throw new ArgumentException("Path positions must be finite.");

            if (startTriangleIndex == goalTriangleIndex)
            {
                cost = Vector3.Distance(startPosition, goalPosition);


                if (reconstructCorridor)
                {
                    int[] triangles = ArrayPool<int>.Shared.Rent(1);
                    triangles[0] = startTriangleIndex;

                    corridor = new NavMeshPathCorridor(triangles, 1, Array.Empty<NavMeshPathCorridor.NavMeshTransition>(), 0);
                }

                return true;
            }

            int slotCount = checked(triangleCount * 3);

            int[]? connectionOffsets = null;
            ConnectionState[]? connections = null;
            SearchNode[]? searchNodes = null;

            try
            {
                // =====================================================
                // 1. Подсчёт всех направленных связей
                // =====================================================

                connectionOffsets = ArrayPool<int>.Shared.Rent(slotCount + 1);

                int connectionCount = 0;

                for (int triangleIndex = 0; triangleIndex < triangleCount; triangleIndex++)
                {
                    for (byte edgeIndex = 0; edgeIndex < 3; edgeIndex++)
                    {
                        int slot = triangleIndex * 3 + edgeIndex;

                        connectionOffsets[slot] = connectionCount;

                        int neighborCount = _navMesh.GetNeighborCount(triangleIndex, edgeIndex);

                        connectionCount = checked(connectionCount + neighborCount);
                    }
                }

                connectionOffsets[slotCount] = connectionCount;

                if (connectionCount == 0)
                    return false;

                // =====================================================
                // 2. Построение состояний направленных связей
                // =====================================================

                connections = ArrayPool<ConnectionState>.Shared.Rent(connectionCount);

                for (int triangleIndex = 0; triangleIndex < triangleCount; triangleIndex++)
                {
                    for (byte edgeIndex = 0; edgeIndex < 3; edgeIndex++)
                    {
                        int slot = triangleIndex * 3 + edgeIndex;

                        int firstConnectionIndex = connectionOffsets[slot];

                        int neighborCount = connectionOffsets[slot + 1] - firstConnectionIndex;

                        if (neighborCount == 0)
                            continue;

                        _navMesh.GetTriangleEdge(triangleIndex, edgeIndex, out Vector3 edgeStart, out Vector3 edgeEnd);

                        Vector3 portalMidpoint = (edgeStart + edgeEnd) * 0.5f;

                        for (int neighborIndex = 0; neighborIndex < neighborCount; neighborIndex++)
                        {
                            _navMesh.GetNeighbor(triangleIndex, edgeIndex, neighborIndex, out int neighborTriangle, out byte neighborEdge);

                            if ((uint)neighborTriangle >= (uint)triangleCount)
                                throw new InvalidOperationException($"Invalid neighbor triangle: {neighborTriangle}.");

                            if (neighborEdge >= 3)
                                throw new InvalidOperationException($"Invalid neighbor edge: {neighborEdge}.");

                            int connectionIndex = firstConnectionIndex + neighborIndex;

                            connections[connectionIndex] = new ConnectionState(
                                triangleIndex,
                                edgeIndex,
                                neighborTriangle,
                                neighborEdge,
                                portalMidpoint);
                        }
                    }
                }

                // =====================================================
                // 3. Инициализация поиска
                // =====================================================

                int startStateIndex = connectionCount;
                int goalStateIndex = connectionCount + 1;

                int stateCount = checked(connectionCount + 2);

                searchNodes = ArrayPool<SearchNode>.Shared.Rent(stateCount);

                for (int i = 0; i < stateCount; i++)
                {
                    searchNodes[i] = new SearchNode(
                        float.PositiveInfinity,
                        -1,
                        false);
                }

                PriorityQueue<QueueEntry, float> openSet = new();

                searchNodes[startStateIndex].GScore = 0f;

                float startHeuristic = Vector3.Distance(startPosition, goalPosition);

                openSet.Enqueue(
                    new QueueEntry(startStateIndex, 0f),
                    startHeuristic);

                bool pathFound = false;

                // =====================================================
                // 4. Основной цикл A*
                // =====================================================

                while (openSet.TryDequeue(out QueueEntry queuedNode, out _))
                {
                    int currentStateIndex = queuedNode.StateIndex;

                    ref SearchNode currentNode = ref searchNodes[currentStateIndex];

                    if (queuedNode.GScore != currentNode.GScore)
                        continue;

                    if (currentNode.IsClosed)
                        continue;

                    currentNode.IsClosed = true;

                    // Дошли до виртуального Goal.
                    if (currentStateIndex == goalStateIndex)
                    {
                        pathFound = true;
                        break;
                    }

                    // -------------------------------------------------
                    // Начальное состояние
                    // -------------------------------------------------

                    if (currentStateIndex == startStateIndex)
                    {
                        ExpandConnections(
                            startTriangleIndex,
                            startPosition,
                            currentNode.GScore,
                            startStateIndex,
                            goalPosition,
                            connectionOffsets,
                            connections,
                            searchNodes,
                            openSet);

                        continue;
                    }

                    // -------------------------------------------------
                    // Обычное состояние: вошли через конкретную связь
                    // -------------------------------------------------

                    ConnectionState incoming = connections[currentStateIndex];

                    int currentTriangleIndex = incoming.ToTriangleIndex;

                    // Если попали в целевой треугольник,
                    // добавляем переход к виртуальному Goal.
                    if (currentTriangleIndex == goalTriangleIndex)
                    {
                        float tentativeGScore = currentNode.GScore + Vector3.Distance(incoming.PortalMidpoint, goalPosition);

                        RelaxState(
                            goalStateIndex,
                            currentStateIndex,
                            tentativeGScore,
                            0f,
                            searchNodes,
                            openSet);

                        continue;
                    }

                    // Продолжаем поиск через все возможные выходы.
                    ExpandConnections(
                        currentTriangleIndex,
                        incoming.PortalMidpoint,
                        currentNode.GScore,
                        currentStateIndex,
                        goalPosition,
                        connectionOffsets,
                        connections,
                        searchNodes,
                        openSet);
                }

                if (!pathFound)
                    return false;

                // =====================================================
                // 5. Восстановление NavMeshPathCorridor
                // =====================================================

                cost = searchNodes[goalStateIndex].GScore;

                if (reconstructCorridor)
                {
                    corridor = ReconstructPath(startTriangleIndex, startStateIndex, goalStateIndex, connectionCount, connections, searchNodes);
                }

                return true;
            }
            finally
            {
                if (connectionOffsets is not null)
                    ArrayPool<int>.Shared.Return(connectionOffsets);

                if (connections is not null)
                    ArrayPool<ConnectionState>.Shared.Return(connections);

                if (searchNodes is not null)
                    ArrayPool<SearchNode>.Shared.Return(searchNodes);
            }
        }

        private static void ExpandConnections(int triangleIndex, Vector3 entryPosition, float currentGScore, int parentStateIndex, Vector3 goalPosition, int[] connectionOffsets, ConnectionState[] connections, SearchNode[] searchNodes, PriorityQueue<QueueEntry, float> openSet)
        {
            for (byte edgeIndex = 0; edgeIndex < 3; edgeIndex++)
            {
                int slot = triangleIndex * 3 + edgeIndex;

                int firstConnectionIndex = connectionOffsets[slot];
                int endConnectionIndex = connectionOffsets[slot + 1];

                for (int connectionIndex = firstConnectionIndex; connectionIndex < endConnectionIndex; connectionIndex++)
                {
                    ConnectionState connection = connections[connectionIndex];

                    // Реальное расстояние внутри текущего треугольника.
                    float transitionCost = Vector3.Distance(entryPosition, connection.PortalMidpoint);

                    float tentativeGScore = currentGScore + transitionCost;

                    // Евклидово расстояние от нового портала до цели.
                    float heuristic = Vector3.Distance(connection.PortalMidpoint, goalPosition);

                    RelaxState(
                        connectionIndex,
                        parentStateIndex,
                        tentativeGScore,
                        heuristic,
                        searchNodes,
                        openSet);
                }
            }
        }

        // =============================================================
        // Обновление состояния поиска
        // =============================================================

        private static void RelaxState(int stateIndex, int parentStateIndex, float tentativeGScore, float heuristic, SearchNode[] searchNodes, PriorityQueue<QueueEntry, float> openSet)
        {
            ref SearchNode node = ref searchNodes[stateIndex];

            if (node.IsClosed)
                return;

            if (tentativeGScore >= node.GScore)
                return;

            node.GScore = tentativeGScore;
            node.ParentStateIndex = parentStateIndex;

            float fScore = tentativeGScore + heuristic;

            openSet.Enqueue(
                new QueueEntry(stateIndex, tentativeGScore),
                fScore);
        }

        // =============================================================
        // Восстановление маршрута
        // =============================================================

        private static NavMeshPathCorridor ReconstructPath(int startTriangleIndex, int startStateIndex, int goalStateIndex, int connectionCount, ConnectionState[] connections, SearchNode[] searchNodes)
        {
            int transitionCount = 0;

            int currentStateIndex = searchNodes[goalStateIndex].ParentStateIndex;

            // Сначала определяем количество переходов.
            while (currentStateIndex != startStateIndex)
            {
                if ((uint)currentStateIndex >= (uint)connectionCount)
                    throw new InvalidOperationException("Path reconstruction failed: invalid parent state.");

                transitionCount++;

                if (transitionCount > connectionCount)
                    throw new InvalidOperationException("Cycle detected during path reconstruction.");

                currentStateIndex = searchNodes[currentStateIndex].ParentStateIndex;
            }

            int triangleCount = transitionCount + 1;

            int[]? triangles = ArrayPool<int>.Shared.Rent(triangleCount);

            NavMeshPathCorridor.NavMeshTransition[]? transitions =
                transitionCount > 0
                    ? ArrayPool<NavMeshPathCorridor.NavMeshTransition>.Shared.Rent(transitionCount)
                    : null;

            try
            {
                int trianglePosition = triangleCount - 1;
                int transitionPosition = transitionCount - 1;

                currentStateIndex = searchNodes[goalStateIndex].ParentStateIndex;

                while (currentStateIndex != startStateIndex)
                {
                    ConnectionState connection = connections[currentStateIndex];

                    triangles[trianglePosition--] = connection.ToTriangleIndex;

                    transitions![transitionPosition--] = new NavMeshPathCorridor.NavMeshTransition(
                        connection.FromTriangleIndex,
                        connection.FromEdgeIndex,
                        connection.ToTriangleIndex,
                        connection.ToEdgeIndex);

                    currentStateIndex = searchNodes[currentStateIndex].ParentStateIndex;
                }

                triangles[0] = startTriangleIndex;

                NavMeshPathCorridor result = new NavMeshPathCorridor(
                    triangles,
                    triangleCount,
                    transitions ?? Array.Empty<NavMeshPathCorridor.NavMeshTransition>(),
                    transitionCount);

                triangles = null;
                transitions = null;

                return result;
            }
            finally
            {
                if (triangles is not null)
                    ArrayPool<int>.Shared.Return(triangles);

                if (transitions is not null)
                    ArrayPool<NavMeshPathCorridor.NavMeshTransition>.Shared.Return(transitions);
            }
        }

        // =============================================================
        // Models
        // =============================================================

        private readonly struct ConnectionState
        {
            public readonly int FromTriangleIndex;
            public readonly byte FromEdgeIndex;

            public readonly int ToTriangleIndex;
            public readonly byte ToEdgeIndex;

            public readonly Vector3 PortalMidpoint;

            public ConnectionState(int fromTriangleIndex, byte fromEdgeIndex, int toTriangleIndex, byte toEdgeIndex, Vector3 portalMidpoint)
            {
                FromTriangleIndex = fromTriangleIndex;
                FromEdgeIndex = fromEdgeIndex;

                ToTriangleIndex = toTriangleIndex;
                ToEdgeIndex = toEdgeIndex;

                PortalMidpoint = portalMidpoint;
            }
        }

        private struct SearchNode
        {
            public float GScore;
            public int ParentStateIndex;
            public bool IsClosed;

            public SearchNode(float gScore, int parentStateIndex, bool isClosed)
            {
                GScore = gScore;
                ParentStateIndex = parentStateIndex;
                IsClosed = isClosed;
            }
        }

        private readonly struct QueueEntry
        {
            public readonly int StateIndex;
            public readonly float GScore;

            public QueueEntry(int stateIndex, float gScore)
            {
                StateIndex = stateIndex;
                GScore = gScore;
            }
        }

        private static bool IsFinite(Vector3 value)
        {
            return float.IsFinite(value.X) && float.IsFinite(value.Y) && float.IsFinite(value.Z);
        }
    }

}
