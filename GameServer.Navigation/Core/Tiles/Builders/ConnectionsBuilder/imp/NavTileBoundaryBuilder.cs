using GameServer.Navigation.Core.Tiles.Links.Meta;
using GameServer.Navigation.Core.Tiles.Links.Models;
using GameServer.Navigation.Core.Tiles.Meta;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.Core.Tiles.Builders.ConnectionsBuilder.imp
{
    internal sealed class NavTileBoundaryBuilder : INavTileBoundaryBuilder
    {
        private const float BoundaryEpsilon = 0.001f;
        private const float BoundaryHeightEpsilon = 0.001f;

        public NavPortalConnection[] Build(
    NavTileMetadata firstMetadata,
    NavTileMetadata secondMetadata,
    NavTileBoundaryAxis axis)
        {
            ArgumentNullException.ThrowIfNull(firstMetadata);
            ArgumentNullException.ThrowIfNull(secondMetadata);

            GetDirections(axis, out var firstDirection, out var secondDirection);

            var connections = new List<NavPortalConnection>();

            for (int i = 0; i < firstMetadata.PortalCount; i++)
            {
                NavTilePortal firstPortal = firstMetadata.Portals[i];

                if (firstPortal.Direction != firstDirection)
                    continue;

                for (int j = 0; j < secondMetadata.PortalCount; j++)
                {
                    NavTilePortal secondPortal = secondMetadata.Portals[j];

                    if (secondPortal.Direction != secondDirection)
                        continue;

                    if (!TryBuildSharedSegment(
                            firstMetadata, firstPortal,
                            secondMetadata, secondPortal,
                            axis, out var sharedSegment))
                        continue;

                    connections.Add(new NavPortalConnection(
                        i,
                        j,
                        sharedSegment));
                }
            }

            return connections.ToArray();
        }


        private static bool TryBuildSharedSegment(
            NavTileMetadata firstMetadata,
            NavTilePortal firstPortal,
            NavTileMetadata secondMetadata,
            NavTilePortal secondPortal,
            NavTileBoundaryAxis axis,
            out NavTileBoundarySegment sharedSegment)
        {
            sharedSegment = default;

            ReadOnlySpan<NavTileBoundaryEdge> firstEdges =
                GetPortalEdges(firstMetadata, firstPortal);

            ReadOnlySpan<NavTileBoundaryEdge> secondEdges =
                GetPortalEdges(secondMetadata, secondPortal);

            float firstStart = GetAlongCoordinate(firstPortal.Start, axis);
            float firstEnd = GetAlongCoordinate(firstPortal.End, axis);

            float secondStart = GetAlongCoordinate(secondPortal.Start, axis);
            float secondEnd = GetAlongCoordinate(secondPortal.End, axis);

            float overlapStart = MathF.Max(
                MathF.Min(firstStart, firstEnd),
                MathF.Min(secondStart, secondEnd));

            float overlapEnd = MathF.Min(
                MathF.Max(firstStart, firstEnd),
                MathF.Max(secondStart, secondEnd));

            if (overlapEnd - overlapStart <= BoundaryEpsilon)
                return false;

            var breakpoints = new List<float>();

            breakpoints.Add(overlapStart);
            breakpoints.Add(overlapEnd);

            AddBreakpoints(firstEdges, axis, overlapStart, overlapEnd, breakpoints);
            AddBreakpoints(secondEdges, axis, overlapStart, overlapEnd, breakpoints);

            breakpoints.Sort();

            int breakpointCount = RemoveDuplicateBreakpoints(breakpoints);

            if (breakpointCount < 2)
                return false;

            float startHeight = 0f;
            float endHeight = 0f;

            float firstStartHeight = 0f;
            float firstEndHeight = 0f;

            float secondStartHeight = 0f;
            float secondEndHeight = 0f;


            for (int i = 0; i < breakpointCount; i++)
            {
                float along = breakpoints[i];

                if (!TryGetHeightAtAlong(firstEdges, axis, along, out float firstHeight))
                    return false;

                if (!TryGetHeightAtAlong(secondEdges, axis, along, out float secondHeight))
                    return false;

                float heightDifference = MathF.Abs(firstHeight - secondHeight);

                float sharedHeight = (firstHeight + secondHeight) * 0.5f;

                if (i == 0)
                {
                    startHeight = sharedHeight;

                    firstStartHeight = firstHeight;
                    secondStartHeight = secondHeight;
                }

                if (i == breakpointCount - 1)
                {
                    endHeight = sharedHeight;

                    firstEndHeight = firstHeight;
                    secondEndHeight = secondHeight;
                }
            }

            sharedSegment = new NavTileBoundarySegment(
                new NavTileBoundaryPoint(overlapStart, startHeight),
                new NavTileBoundaryPoint(overlapEnd, endHeight),

                new NavTileBoundaryPoint(overlapStart, firstStartHeight),
                new NavTileBoundaryPoint(overlapEnd, firstEndHeight),

                new NavTileBoundaryPoint(overlapStart, secondStartHeight),
                new NavTileBoundaryPoint(overlapEnd, secondEndHeight));

            return true;
        }

        private static void AddBreakpoints(
    ReadOnlySpan<NavTileBoundaryEdge> edges,
    NavTileBoundaryAxis axis,
    float overlapStart,
    float overlapEnd,
    List<float> breakpoints)
        {
            foreach (ref readonly var edge in edges)
            {
                float start = GetAlongCoordinate(edge.Start, axis);
                float end = GetAlongCoordinate(edge.End, axis);

                AddBreakpoint(start, overlapStart, overlapEnd, breakpoints);
                AddBreakpoint(end, overlapStart, overlapEnd, breakpoints);
            }
        }

        private static void AddBreakpoint(
    float coordinate,
    float overlapStart,
    float overlapEnd,
    List<float> breakpoints)
        {
            if (coordinate <= overlapStart + BoundaryEpsilon)
                return;

            if (coordinate >= overlapEnd - BoundaryEpsilon)
                return;

            breakpoints.Add(coordinate);
        }

        private static float GetAlongCoordinate(Vector3 position, NavTileBoundaryAxis axis)
        {
            return axis switch
            {
                NavTileBoundaryAxis.X => position.Z,
                NavTileBoundaryAxis.Z => position.X,
                _ => throw new ArgumentOutOfRangeException(nameof(axis))
            };
        }

        private static int RemoveDuplicateBreakpoints(List<float> breakpoints)
        {
            int uniqueCount = 0;

            for (int i = 0; i < breakpoints.Count; i++)
            {
                float current = breakpoints[i];

                if (uniqueCount > 0 &&
                    MathF.Abs(current - breakpoints[uniqueCount - 1]) <= BoundaryEpsilon)
                    continue;

                breakpoints[uniqueCount++] = current;
            }

            if (uniqueCount < breakpoints.Count)
                breakpoints.RemoveRange(uniqueCount, breakpoints.Count - uniqueCount);

            return uniqueCount;
        }

        private static bool TryGetHeightAtAlong(
    ReadOnlySpan<NavTileBoundaryEdge> edges,
    NavTileBoundaryAxis axis,
    float along,
    out float height)
        {
            height = 0f;

            bool found = false;

            foreach (ref readonly var edge in edges)
            {
                float startAlong = GetAlongCoordinate(edge.Start, axis);
                float endAlong = GetAlongCoordinate(edge.End, axis);

                float minAlong = MathF.Min(startAlong, endAlong);
                float maxAlong = MathF.Max(startAlong, endAlong);

                if (along < minAlong - BoundaryEpsilon ||
                    along > maxAlong + BoundaryEpsilon)
                    continue;

                float delta = endAlong - startAlong;

                if (MathF.Abs(delta) <= BoundaryEpsilon)
                {
                    if (MathF.Abs(edge.Start.Y - edge.End.Y) > BoundaryEpsilon)
                        return false;

                    if (MathF.Abs(along - startAlong) > BoundaryEpsilon)
                        continue;

                    if (!TryAcceptHeight((edge.Start.Y + edge.End.Y) * 0.5f, ref height, ref found))
                        return false;

                    continue;
                }

                float t = (along - startAlong) / delta;

                if (t < -BoundaryEpsilon || t > 1f + BoundaryEpsilon)
                    continue;

                t = Math.Clamp(t, 0f, 1f);

                float candidateHeight = edge.Start.Y + (edge.End.Y - edge.Start.Y) * t;

                if (!TryAcceptHeight(candidateHeight, ref height, ref found))
                    return false;
            }

            return found;
        }

        private static bool TryAcceptHeight(float candidate, ref float height, ref bool found)
        {
            if (!found)
            {
                height = candidate;
                found = true;
                return true;
            }

            return MathF.Abs(height - candidate) <= BoundaryEpsilon;
        }

        private static ReadOnlySpan<NavTileBoundaryEdge> GetPortalEdges(
            NavTileMetadata metadata,
            NavTilePortal portal)
        {
            int start = portal.FirstBoundaryEdgeIndex;
            int count = portal.BoundaryEdgeCount;

            if (start < 0 || count <= 0 || start > metadata.BoundaryEdgeCount - count)
                throw new InvalidOperationException("Invalid portal boundary edge range.");

            return metadata.BoundaryEdges.AsSpan(start, count);
        }

        private void GetDirections(NavTileBoundaryAxis axis, out NavTileDirection firstDirection, out NavTileDirection secondDirection)
        {
            switch (axis)
            {
                case NavTileBoundaryAxis.X:
                    firstDirection = NavTileDirection.East;
                    secondDirection = NavTileDirection.West;
                    break;

                case NavTileBoundaryAxis.Z:
                    firstDirection = NavTileDirection.North;
                    secondDirection = NavTileDirection.South;
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(axis));
            }
        }
    }
}
