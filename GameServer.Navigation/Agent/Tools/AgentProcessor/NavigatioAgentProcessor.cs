using GameServer.Application.Messaging;
using GameServer.Domain.Services.Navigation;
using GameServer.Domain.SessionWorld.Meta.Interfaces;
using GameServer.Navigation.Agent.Tools.AgentProcessor.Context;
using GameServer.Navigation.NavigationMesh.Query.Exceptions;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.Agent.Tools.AgentProcessor
{
    public class NavigatioAgentProcessor
    {
        private readonly INavigationWorld _linkedWorld;
        private readonly IChunksSettings _chunkSettings;

        public NavigatioAgentProcessor(INavigationWorld linkedWorld,IChunksSettings chunksSettings)
        {
            _linkedWorld = linkedWorld;
            _chunkSettings = chunksSettings;
        }

        public void ProcessNavPath<T>(ref T context) where T : IAgentProcessorContext
        {
            ReadOnlySpan<Vector3> points = context.ReferencePointsArray[..context.ReferencePointsCount];

            int pointIndex = context.ReferencePointIndex;

            if (!TryGetDirection(context.CurrentPosition, points, ref pointIndex, context.WaypointReachDistance, out Vector3 direction))
            {
                context.DesiredDirection = Vector3.Zero;
                context.ReferencePointIndex = pointIndex;
                return;
            }

            context.DesiredDirection = direction;
            context.ReferencePointIndex = pointIndex;
        }

        public bool TryBuildPath<T>(Vector3 fromPoint, Vector3 destinationPoint,ref T buildedAgentContext) where T : IAgentProcessorContext
        {
            Vector2 sourceTile = DefineTille(fromPoint);
            Vector2 destinationTile = DefineTille(destinationPoint);

            if (sourceTile != destinationTile)
                throw new NotImplementedException();

            var sourceNavTile = _linkedWorld.GetNavTile(sourceTile);

            while (true)
            {
                try
                {
                    sourceNavTile.GetPath(fromPoint, destinationPoint, buildedAgentContext.ReferencePointsArray, out var ReferencePointsCount);
                    buildedAgentContext.ReferencePointsCount = ReferencePointsCount;

                    return true;
                }
                catch (NoPathException ex)
                {
                    return false;
                }
                catch (ArgumentException ex)
                {
                    buildedAgentContext.ExpandArray();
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
