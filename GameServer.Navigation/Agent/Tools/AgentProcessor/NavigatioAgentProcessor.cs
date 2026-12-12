using GameServer.Application.Messaging;
using GameServer.Domain.Services.Navigation;
using GameServer.Domain.Services.Navigation.DTO;
using GameServer.Domain.SessionWorld.Meta.Interfaces;
using GameServer.Navigation.Agent.Tools.AgentProcessor.Context;
using GameServer.Navigation.Agent.Tools.AgentProcessor.Models;
using GameServer.Navigation.Agent.Tools.AgentProcessor.Services.PathService;
using GameServer.Navigation.Agent.Tools.AgentProcessor.Services.PathService.Model;
using GameServer.Navigation.Core.Tiles;
using GameServer.Navigation.Core.Tiles.Meta;
using GameServer.Navigation.NavigationMesh.Query.Exceptions;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.Agent.Tools.AgentProcessor
{
    public class NavigatioAgentProcessor
    {
        private readonly INavigationWorld _linkedWorld;
        private readonly INavigationWorldPortalGraph _navWorldGraph;
        private readonly IChunksSettings _chunkSettings;
        private readonly INavTilePathService _navTilePathService;

        public NavigatioAgentProcessor(INavigationWorld linkedWorld, INavigationWorldPortalGraph navWordlGraph, IChunksSettings chunksSettings, INavTilePathService navTilePathService)
        {
            _linkedWorld = linkedWorld;
            _chunkSettings = chunksSettings;
            _navWorldGraph = navWordlGraph;
            _navTilePathService = navTilePathService;
        }

        public void ProcessNavPath<T>(ref T context) where T : IAgentProcessorContext
        {
            NavigationPath? navigationPath = context.NavigationPath;

            if (navigationPath is null)
            {
                context.DesiredDirection = Vector3.Zero;
                return;
            }

            while (context.CurrentNavTilePathIndex < navigationPath.Segments.Length)
            {
                NavTileLocalPath currentPath = navigationPath.Segments[context.CurrentNavTilePathIndex];

                ReadOnlySpan<Vector3> points = currentPath.ReferencePoints.AsSpan(0, currentPath.ReferencePointsCount);

                int pointIndex = context.ReferencePointIndex;

                if (TryGetDirection(context.CurrentPosition, points, ref pointIndex, context.WaypointReachDistance, out Vector3 direction))
                {
                    context.DesiredDirection = direction;
                    context.ReferencePointIndex = pointIndex;
                    return;
                }

                // Текущий локальный маршрут завершён.
                context.CurrentNavTilePathIndex++;
                context.ReferencePointIndex = 0;
            }

            // Все локальные маршруты завершены.
            context.DesiredDirection = Vector3.Zero;
        }

        public async Task<T> TryBuildPath<T>(Vector3 fromPoint, Vector3 destinationPoint, T buildedAgentContext)
    where T : struct, IAgentProcessorContext
        {
            Vector2 sourceTile = DefineTille(fromPoint);
            Vector2 destinationTile = DefineTille(destinationPoint);

            NavTilePath globalPath = await _navTilePathService.TryGetPathThroughNavTiles(fromPoint, destinationPoint) ?? throw new NoPathException();


            NavigationPath navigationPath = BuildLocalPaths(globalPath, fromPoint, destinationPoint);

            buildedAgentContext.NavigationPath = navigationPath;

            return buildedAgentContext;
        }

        private NavigationPath BuildLocalPaths(NavTilePath globalPath, Vector3 fromPoint, Vector3 destinationPoint)
        {
            int tileCount = globalPath.Steps.Length;

            if (tileCount == 0)
                throw new NoPathException();

            if (globalPath.Transitions.Length != tileCount - 1)
                throw new InvalidOperationException("Invalid NavTile path transitions.");

            var transitionPoints = new Vector3[globalPath.Transitions.Length];

            for (int i = 0; i < globalPath.Transitions.Length; i++)
            {
                var transition = globalPath.Transitions[i];

                transitionPoints[i] = _navWorldGraph.GetTransitionPoint(
                    transition.BoundaryKey,
                    transition.SharedSegment);
            }

            var localPaths = new NavTileLocalPath[tileCount];

            for (int i = 0; i < tileCount; i++)
            {
                var step = globalPath.Steps[i];

                if (i > 0 && globalPath.Transitions[i - 1].ToPortalIndex != step.EntryPortalIndex)
                    throw new InvalidOperationException("Entry portal does not match previous transition.");

                if (i < tileCount - 1 && globalPath.Transitions[i].FromPortalIndex != step.ExitPortalIndex)
                    throw new InvalidOperationException("Exit portal does not match next transition.");

                Vector3 entryPoint = i == 0 ? fromPoint : transitionPoints[i - 1];
                Vector3 exitPoint = i == tileCount - 1 ? destinationPoint : transitionPoints[i];

                var navTile = (NavigationTile)_linkedWorld.GetNavTile(step.NavTileCoordinates);
                Vector3[] referencePoints = BuildLocalPath(navTile, entryPoint, exitPoint);

                localPaths[i] = new NavTileLocalPath(navTile, step, entryPoint, exitPoint, referencePoints);
            }

            return new NavigationPath(localPaths, globalPath.TotalCost);
        }

        private static Vector3[] BuildLocalPath(NavigationTile navTile, Vector3 entryPoint, Vector3 exitPoint)
        {
            int initialCapacity = 16;

            while (true)
            {
                Vector3[] rentedBuffer = ArrayPool<Vector3>.Shared.Rent(initialCapacity);

                try
                {
                    try
                    {
                        navTile.GetPath(entryPoint, exitPoint, rentedBuffer, out int referencePointsCount);

                        var referencePoints = new Vector3[referencePointsCount];

                        rentedBuffer.AsSpan(0, referencePointsCount).CopyTo(referencePoints);

                        return referencePoints;
                    }
                    catch (ArgumentException)
                    {
                        initialCapacity = checked(rentedBuffer.Length * 2);
                    }
                }
                finally
                {
                    ArrayPool<Vector3>.Shared.Return(rentedBuffer);
                }
            }
        }

        private bool TryGetDirection(Vector3 position, ReadOnlySpan<Vector3> points, ref int pointIndex, float reachDistance, out Vector3 direction)
        {
            direction = Vector3.Zero;

            float reachDistanceSquared = reachDistance * reachDistance;

            while (pointIndex < points.Length)
            {
                Vector3 target = points[pointIndex];
                Vector3 toTarget = target - position;

                toTarget.Y = 0f;

                if (toTarget.LengthSquared() <= reachDistanceSquared)
                {
                    pointIndex++;
                    continue;
                }

                Vector3 previous = pointIndex > 0 ? points[pointIndex - 1] : position;
                Vector3 segment = target - previous;
                segment.Y = 0f;

                if (Vector3.Dot(toTarget, segment) <= 0f)
                {
                    pointIndex++;
                    continue;
                }

                direction = Vector3.Normalize(toTarget);
                return true;
            }

            return false;
        }

        private Vector2 DefineTille(Vector3 fromPoint)
        {
            var chunkSize = _chunkSettings.ChunkSize;   // Vector2
            var chunkPivot = _chunkSettings.Pivot;      // Vector2, 0..1

            var x = (float)Math.Floor(fromPoint.X / chunkSize + chunkPivot.X);
            var y = (float)Math.Floor(fromPoint.Z / chunkSize + chunkPivot.Y);

            return new Vector2(x, y);
        }
    }
}
