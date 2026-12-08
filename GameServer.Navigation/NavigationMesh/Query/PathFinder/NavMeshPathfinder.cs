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
    internal class NavMeshPathfinder
    {
        private NavMesh _navMesh;

        public NavMeshPathfinder(NavMesh navMesh)
        {
            _navMesh = navMesh;
        }


        public bool TryFindPath(int startTriangleIndex, int goalTriangleIndex, out NavMeshPathCorridor corridor)
        {
            corridor = null;

            int triangleCount = _navMesh.TriangleCount;

            if ((uint)startTriangleIndex >= (uint)triangleCount)
                throw new ArgumentOutOfRangeException(nameof(startTriangleIndex));

            if ((uint)goalTriangleIndex >= (uint)triangleCount)
                throw new ArgumentOutOfRangeException(nameof(goalTriangleIndex));


            int debugTriangleIndex = 136;
            for (byte edgeIndex = 0; edgeIndex < 3; edgeIndex++)
            {
                _navMesh.GetTriangleEdge(debugTriangleIndex, edgeIndex, out Vector3 edgeStart, out Vector3 edgeEnd);

                int neighborCount = _navMesh.GetNeighborCount(debugTriangleIndex, edgeIndex);

                Console.WriteLine($"========== TRIANGLE {debugTriangleIndex} EDGE {edgeIndex} ==========");
                Console.WriteLine($"Edge: {edgeStart} -> {edgeEnd}");
                Console.WriteLine($"Neighbor Count: {neighborCount}");

                for (int i = 0; i < neighborCount; i++)
                {
                    _navMesh.GetNeighbor(debugTriangleIndex, edgeIndex, i, out int neighborTriangle, out byte neighborEdge);

                    Console.WriteLine($"Neighbor: Triangle {neighborTriangle}, Edge {neighborEdge}");
                }
            }


            if (startTriangleIndex == goalTriangleIndex)
            {
                int[] triangles = ArrayPool<int>.Shared.Rent(1);

                triangles[0] = startTriangleIndex;

                corridor = new NavMeshPathCorridor(
                    triangles,
                    1,
                    Array.Empty<NavMeshTransition>(),
                    0);

                return true;
            }


            SearchNode[] searchNodes =
                ArrayPool<SearchNode>.Shared.Rent(triangleCount);

            try
            {
                // Инициализируем состояние каждого треугольника.
                for (int i = 0; i < triangleCount; i++)
                {
                    searchNodes[i] = new SearchNode(i);
                }

                PriorityQueue<SearchNode, float> openSet = new();

                // Начальный узел.
                ref SearchNode startNode =
                    ref searchNodes[startTriangleIndex];

                startNode.GScore = 0f;

                startNode.FScore = Heuristic(
                    startTriangleIndex,
                    goalTriangleIndex);

                openSet.Enqueue(
                    startNode,
                    startNode.FScore);

                bool pathFound = false;
                while (openSet.TryDequeue(out SearchNode queuedNode, out float currentNodeCoast))
                {
                    int currentTriangleIndex = queuedNode.TriangleIndex;

                    ref SearchNode currentNode = ref searchNodes[currentTriangleIndex];

                    if (queuedNode.GScore != currentNode.GScore)
                        continue;

                    if (currentNode.IsClosed)
                        continue;

                    currentNode.IsClosed = true;

                    if (currentTriangleIndex == goalTriangleIndex)
                    {
                        pathFound = true;
                        break;
                    }

                    for (byte edgeIndex = 0; edgeIndex < 3; edgeIndex++)
                    {
                        int neighborCount = _navMesh.GetNeighborCount(currentTriangleIndex, edgeIndex);

                        for (int i = 0; i < neighborCount; i++)
                        {
                            _navMesh.GetNeighbor(currentTriangleIndex, edgeIndex, i, out int neighborTriangle, out byte neighborEdge);

                            ref SearchNode neighborNode = ref searchNodes[neighborTriangle];

                            if (neighborNode.IsClosed)
                                continue;

                            float tentativeGScore = currentNode.GScore + GetTransitionCost(currentTriangleIndex, neighborTriangle);

                            if (tentativeGScore >= neighborNode.GScore)
                                continue;

                            neighborNode.ParentTriangleIndex = currentTriangleIndex;
                            neighborNode.ParentEdgeIndex = edgeIndex;
                            neighborNode.EntryEdgeIndex = neighborEdge;
                            neighborNode.GScore = tentativeGScore;
                            neighborNode.FScore = tentativeGScore + Heuristic(neighborTriangle, goalTriangleIndex);

                            openSet.Enqueue(neighborNode, neighborNode.FScore);
                        }
                    }
                }

                if (!pathFound)
                    return false;

                corridor = ReconstructPath(startTriangleIndex, goalTriangleIndex, searchNodes, triangleCount);

                //int[] directTriangles = { 121, 122, 123, 133, 134, 135, 136, 137 };

                //float directPathCost = 0f;

                //for (int i = 0; i < directTriangles.Length - 1; i++)
                //{
                //    directPathCost += GetTransitionCost(directTriangles[i], directTriangles[i + 1]);
                //}

                //Console.WriteLine($"A* GScore: {searchNodes[goalTriangleIndex].GScore}");
                //Console.WriteLine($"Direct Corridor GScore: {directPathCost}");

                //Console.WriteLine("A* selected corridor:");

                //foreach (int triangle in corridor.Triangles)
                //{
                //    Console.Write($"{triangle} -> ");
                //}

                //Console.WriteLine();

                return true;
            }
            finally
            {
                ArrayPool<SearchNode>.Shared.Return(searchNodes);
            }
        }

        private NavMeshPathCorridor ReconstructPath(int startTriangleIndex, int goalTriangleIndex, SearchNode[] searchNodes, int maxTriangleCount)
        {
            int triangleCount = 1;

            int current = goalTriangleIndex;

            while (current != startTriangleIndex)
            {
                if ((uint)current >= (uint)maxTriangleCount)
                    throw new InvalidOperationException("Invalid triangle index during path reconstruction.");

                int parent = searchNodes[current].ParentTriangleIndex;

                if ((uint)parent >= (uint)maxTriangleCount)
                    throw new InvalidOperationException("Path reconstruction failed: parent not found.");

                current = parent;

                triangleCount++;

                if (triangleCount > maxTriangleCount)
                    throw new InvalidOperationException("Cycle detected during path reconstruction.");
            }

            int transitionCount = triangleCount - 1;

            int[] triangles =
    ArrayPool<int>.Shared.Rent(triangleCount);

            NavMeshTransition[] transitions =
                transitionCount > 0
                    ? ArrayPool<NavMeshTransition>.Shared.Rent(transitionCount)
                    : Array.Empty<NavMeshTransition>();

            try
            {
                int trianglePosition = triangleCount - 1;
                int transitionPosition = transitionCount - 1;

                current = goalTriangleIndex;

                triangles[trianglePosition--] = current;

                while (current != startTriangleIndex)
                {
                    SearchNode node = searchNodes[current];

                    int parent = node.ParentTriangleIndex;

                    byte parentEdge = node.ParentEdgeIndex;
                    byte entryEdge = node.EntryEdgeIndex;

                    transitions[transitionPosition--] = new NavMeshTransition(parent, parentEdge, current, entryEdge);

                    current = parent;

                    triangles[trianglePosition--] = current;
                }

                NavMeshPathCorridor corridor = new(triangles, triangleCount, transitions, transitionCount);

                triangles = null;
                transitions = null;

                return corridor;
            }
            finally
            {
                if (triangles != null && triangles.Length > 0)
                {
                    ArrayPool<int>.Shared.Return(triangles);
                }

                if (transitions != null && transitions.Length > 0)
                {
                    ArrayPool<NavMeshTransition>.Shared.Return(transitions);
                }
            }
        }

        private float GetTransitionCost(int currentTriangleIndex, int neighborTriangleIndex)
        {
            Vector3 currentCenter =
    _navMesh.GetTriangleCenter(currentTriangleIndex);

            Vector3 neighborCenter =
                _navMesh.GetTriangleCenter(neighborTriangleIndex);

            return Vector3.Distance(
                currentCenter,
                neighborCenter);
        }

        private float Heuristic(
    int currentTriangleIndex,
    int goalTriangleIndex)
        {
            Vector3 currentCenter =
                _navMesh.GetTriangleCenter(currentTriangleIndex);

            Vector3 goalCenter =
                _navMesh.GetTriangleCenter(goalTriangleIndex);

            return Vector3.Distance(
                currentCenter,
                goalCenter);
        }

        private struct SearchNode
        {
            private const byte InvalidEdgeIndex = byte.MaxValue;


            // Треугольник, которому соответствует узел.
            public int TriangleIndex;

            // Родительский треугольник.
            public int ParentTriangleIndex;

            // Ребро родительского треугольника,
            // через которое мы перешли.
            public byte ParentEdgeIndex;

            // Ребро текущего треугольника,
            // через которое мы вошли.
            public byte EntryEdgeIndex;

            // Стоимость пути от начала до текущего узла.
            public float GScore;

            // Общая оценка: GScore + Heuristic.
            public float FScore;

            // Был ли узел уже обработан.
            public bool IsClosed;

            public SearchNode(int triangleIndex)
            {
                TriangleIndex = triangleIndex;

                ParentTriangleIndex = -1;
                ParentEdgeIndex = InvalidEdgeIndex;
                EntryEdgeIndex = InvalidEdgeIndex;

                GScore = float.PositiveInfinity;
                FScore = float.PositiveInfinity;

                IsClosed = false;
            }
        }
    }
}
