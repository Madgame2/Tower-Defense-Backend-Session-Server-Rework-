using GameServer.Domain.Services.Navigation;
using GameServer.Domain.Services.Navigation.DTO;
using GameServer.Domain.SessionWorld.Meta.Interfaces;
using GameServer.Navigation.Agent.Tools.AgentProcessor.Services.PathService.Model;
using GameServer.Navigation.Core.Tiles;
using GameServer.Navigation.Core.Tiles.Meta;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using System.Transactions;
using static GameServer.Navigation.Agent.Tools.AgentProcessor.NavigatioAgentProcessor;

namespace GameServer.Navigation.Agent.Tools.AgentProcessor.Services.PathService.Imp
{
    public sealed class NavTilePathService : INavTilePathService
    {
        private readonly INavigationWorld _linkedWorld;
        private readonly INavigationWorldPortalGraph _navWorldGraph;
        private readonly IChunksSettings _chunkSettings;

        private const float ExternalTransitionCost = 0f;

        public NavTilePathService(INavigationWorld linkedWorld, INavigationWorldPortalGraph navWorldGraph, IChunksSettings chunkSettings)
        {
            ArgumentNullException.ThrowIfNull(linkedWorld);
            ArgumentNullException.ThrowIfNull(navWorldGraph);
            ArgumentNullException.ThrowIfNull(chunkSettings);

            _linkedWorld = linkedWorld;
            _navWorldGraph = navWorldGraph;
            _chunkSettings = chunkSettings;
        }

        public async Task<NavTilePath?> TryGetPathThroughNavTiles(Vector3 fromPoint, Vector3 destinationPoint)
        {
            Vector2 sourceTile = DefineTille(fromPoint);
            Vector2 destinationTile = DefineTille(destinationPoint);

            if (sourceTile == destinationTile)
            {
                var node = new NavTileTraversalNode(
                    sourceTile,
                    NavTileTraversalNode.NoPortal,
                    NavTileTraversalNode.NoPortal);

                return new NavTilePath(new[] { node }, Array.Empty<NavTilePathTransition>(), 0f);
            }

            var sourceNavTile = (NavigationTile)await _linkedWorld.GetNavTileAsync(sourceTile);

            float tileSize = sourceNavTile.Metadata.TileBounds.Size;

            int maxPortalsCount = sourceNavTile.Metadata.PortalCount;

            if (maxPortalsCount == 0)
                return null;

            AvilablePortalInNavTile[] rentedBuffer =
                ArrayPool<AvilablePortalInNavTile>.Shared.Rent(maxPortalsCount);

            try
            {
                sourceNavTile.GetReachablePortals(fromPoint, rentedBuffer.AsSpan(0, maxPortalsCount), out int portalsCount);

                var openSet = new PriorityQueue<(NavTileTraversalNode Node, float Cost), float>();

                var bestCosts = new Dictionary<NavTileTraversalNode, float>();
                var cameFrom = new Dictionary<NavTileTraversalNode, NavTilePathParent>();

                // Начальные узлы — достижимые порталы исходного NavTile.
                for (int i = 0; i < portalsCount; i++)
                {
                    var availablePortal = rentedBuffer[i];

                    var node = new NavTileTraversalNode(
                        availablePortal.NavTileCoardinate,
                        NavTileTraversalNode.NoPortal,
                        availablePortal.PortaIndex);

                    float initialCost = availablePortal.Coast;

                    if (bestCosts.TryGetValue(node, out float previousCost) && previousCost <= initialCost)
                        continue;

                    bestCosts[node] = initialCost;

                    float heuristic = CalculateHeuristic(node.NavTileCoordinates, destinationTile, tileSize);

                    openSet.Enqueue((node, initialCost), initialCost + heuristic);
                }

                while (openSet.TryDequeue(out var queuedNode, out _))
                {
                    NavTileTraversalNode currentNode = queuedNode.Node;
                    float currentCost = queuedNode.Cost;

                    // Отбрасываем устаревшие записи очереди.
                    if (!bestCosts.TryGetValue(currentNode, out float bestCost) || currentCost > bestCost)
                        continue;

                    // Конечный узел извлечён из очереди — маршрут найден.
                    if (currentNode.NavTileCoordinates == destinationTile &&
                        currentNode.ExitPortalIndex == NavTileTraversalNode.NoPortal)
                    {
                        return BuildPath(currentNode, currentCost, cameFrom);
                    }

                    var currentTile = (NavigationTile)await _linkedWorld.GetNavTileAsync(currentNode.NavTileCoordinates);

                    var neighborPortal = await _navWorldGraph.GetExternalNeighborsAsync(
                        currentTile,
                        currentNode.ExitPortalIndex);

                    if (neighborPortal is not { } entryPortal)
                        continue;

                    // Сохраняем геометрию именно того внешнего соединения,
                    // через которое попали в соседний NavTile.
                    var transition = new NavTilePathTransition(
                        entryPortal.BoundaryKey,
                        currentNode.ExitPortalIndex,
                        entryPortal.EntryPortalIndex,
                        entryPortal.SharedSegment);

                    // Внешний переход сразу приводит в целевой NavTile.
                    if (entryPortal.NavTileCoordinates == destinationTile)
                    {
                        var destinationNode = new NavTileTraversalNode(
                            entryPortal.NavTileCoordinates,
                            entryPortal.EntryPortalIndex,
                            NavTileTraversalNode.NoPortal);

                        float newCost = currentCost + ExternalTransitionCost;

                        if (bestCosts.TryGetValue(destinationNode, out float previousCost) && previousCost <= newCost)
                            continue;

                        bestCosts[destinationNode] = newCost;
                        cameFrom[destinationNode] = new NavTilePathParent(currentNode, transition);

                        // У целевого узла эвристика равна нулю.
                        openSet.Enqueue((destinationNode, newCost), newCost);

                        continue;
                    }

                    // Получаем внутренние связи соседнего NavTile.
                    var neighborTile = (NavigationTile)await _linkedWorld.GetNavTileAsync(
                        entryPortal.NavTileCoordinates);

                    int maxConnectionsCount = neighborTile.Metadata.PortalConnectionCount;

                    if (maxConnectionsCount == 0)
                        continue;

                    var connectionsBuffer =
                        ArrayPool<NavTilePortalConnection>.Shared.Rent(maxConnectionsCount);

                    try
                    {
                        int availableConnectionsCount = neighborTile.GetPortalConnections(
                            entryPortal.EntryPortalIndex,
                            connectionsBuffer);

                        for (int i = 0; i < availableConnectionsCount; i++)
                        {
                            var connection = connectionsBuffer[i];

                            // Оба индекса относятся к neighborTile.
                            // FromPortalIndex — вход, ToPortalIndex — выход.
                            var newNode = new NavTileTraversalNode(
                                entryPortal.NavTileCoordinates,
                                connection.FromPortalIndex,
                                connection.ToPortalIndex);

                            float newCost = currentCost + ExternalTransitionCost + connection.Cost;

                            // Пропускаем состояние, если уже известен не худший путь.
                            if (bestCosts.TryGetValue(newNode, out float previousCost) && previousCost <= newCost)
                                continue;

                            bestCosts[newNode] = newCost;
                            cameFrom[newNode] = new NavTilePathParent(currentNode, transition);

                            float heuristic = CalculateHeuristic(
                                newNode.NavTileCoordinates,
                                destinationTile,
                                tileSize);

                            openSet.Enqueue((newNode, newCost), newCost + heuristic);
                        }
                    }
                    finally
                    {
                        ArrayPool<NavTilePortalConnection>.Shared.Return(connectionsBuffer);
                    }
                }

                return null;
            }
            finally
            {
                ArrayPool<AvilablePortalInNavTile>.Shared.Return(rentedBuffer);
            }
        }

        private static NavTilePath BuildPath(
            NavTileTraversalNode destinationNode,
            float totalCost,
            Dictionary<NavTileTraversalNode, NavTilePathParent> cameFrom)
        {
            var reversedSteps = new List<NavTileTraversalNode>();
            var reversedTransitions = new List<NavTilePathTransition>();

            var currentNode = destinationNode;

            reversedSteps.Add(currentNode);

            while (cameFrom.TryGetValue(currentNode, out var parent))
            {
                reversedTransitions.Add(parent.Transition);

                currentNode = parent.PreviousNode;
                reversedSteps.Add(currentNode);
            }

            reversedSteps.Reverse();
            reversedTransitions.Reverse();

            return new NavTilePath(
                reversedSteps.ToArray(),
                reversedTransitions.ToArray(),
                totalCost);
        }

        private static float CalculateHeuristic(Vector2 currentTile, Vector2 destinationTile, float tileSize)
        {
            float tileDistanceX = MathF.Max(0f, MathF.Abs(currentTile.X - destinationTile.X) - 1f);
            float tileDistanceZ = MathF.Max(0f, MathF.Abs(currentTile.Y - destinationTile.Y) - 1f);

            float distanceX = tileDistanceX * tileSize;
            float distanceZ = tileDistanceZ * tileSize;

            return MathF.Sqrt(distanceX * distanceX + distanceZ * distanceZ);
        }

        private Vector2 DefineTille(Vector3 fromPoint)
        {
            var chunkSize = _chunkSettings.ChunkSize;
            var chunkPivot = _chunkSettings.Pivot;

            var x = (float)Math.Floor(fromPoint.X / chunkSize + chunkPivot.X);
            var y = (float)Math.Floor(fromPoint.Z / chunkSize + chunkPivot.Y);

            return new Vector2(x, y);
        }

        private readonly record struct NavTilePathParent(
            NavTileTraversalNode PreviousNode,
            NavTilePathTransition Transition);
    }
}
