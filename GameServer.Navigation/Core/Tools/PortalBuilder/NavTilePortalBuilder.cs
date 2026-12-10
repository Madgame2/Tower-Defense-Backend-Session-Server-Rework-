using GameServer.Domain.SessionWorld.Services.IndicesService.Interfaces;
using GameServer.Navigation.Core.Tiles.Meta;
using GameServer.Navigation.Core.Tools.PortalBuilder.Models;
using GameServer.Navigation.NavigationMesh.Query.Models;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.Core.Tools.PortalBuilder
{
    internal static class NavTilePortalBuilder
    {
        private const float ConnectionEpsilon = 0.001f;

        private static readonly float ConnectionEpsilonSquared = ConnectionEpsilon * ConnectionEpsilon;

        private static readonly BoundaryEndpointComparer EndpointComparer = new();
        private static readonly EdgeSortEntryComparer EdgeSortComparer = new();

        public static int Build(NavTileBoundaryEdge[] boundaryEdges, Span<NavTilePortal> portalsBuffer)
        {
            ArgumentNullException.ThrowIfNull(boundaryEdges);

            int edgeCount = boundaryEdges.Length;

            if (edgeCount == 0)
                return 0;

            if (portalsBuffer.Length < edgeCount)
                throw new ArgumentException("Portal buffer is too small.", nameof(portalsBuffer));

            int endpointCount = checked(edgeCount * 2);

            BoundaryEndpoint[]? endpointsBuffer = null;
            int[]? parentsBuffer = null;
            EdgeSortEntry[]? sortEntriesBuffer = null;
            NavTileBoundaryEdge[]? sortedEdgesBuffer = null;

            try
            {
                endpointsBuffer = ArrayPool<BoundaryEndpoint>.Shared.Rent(endpointCount);
                parentsBuffer = ArrayPool<int>.Shared.Rent(edgeCount);
                sortEntriesBuffer = ArrayPool<EdgeSortEntry>.Shared.Rent(edgeCount);
                sortedEdgesBuffer = ArrayPool<NavTileBoundaryEdge>.Shared.Rent(edgeCount);

                Span<BoundaryEndpoint> endpoints = endpointsBuffer.AsSpan(0, endpointCount);
                Span<int> parents = parentsBuffer.AsSpan(0, edgeCount);
                Span<EdgeSortEntry> sortEntries = sortEntriesBuffer.AsSpan(0, edgeCount);

                InitializeEndpoints(boundaryEdges, endpoints, parents);

                Array.Sort(endpointsBuffer, 0, endpointCount, EndpointComparer);

                ConnectBoundaryEdges(endpoints, parents);

                BuildSortEntries(boundaryEdges, parents, sortEntries);

                Array.Sort(sortEntriesBuffer, 0, edgeCount, EdgeSortComparer);

                ReorderBoundaryEdges(boundaryEdges, sortEntries, sortedEdgesBuffer);

                return BuildPortals(boundaryEdges, sortEntries, portalsBuffer);
            }
            finally
            {
                if (sortedEdgesBuffer is not null)
                    ArrayPool<NavTileBoundaryEdge>.Shared.Return(sortedEdgesBuffer);

                if (sortEntriesBuffer is not null)
                    ArrayPool<EdgeSortEntry>.Shared.Return(sortEntriesBuffer);

                if (parentsBuffer is not null)
                    ArrayPool<int>.Shared.Return(parentsBuffer);

                if (endpointsBuffer is not null)
                    ArrayPool<BoundaryEndpoint>.Shared.Return(endpointsBuffer);
            }
        }

        private static int BuildPortals(NavTileBoundaryEdge[] boundaryEdges, Span<EdgeSortEntry> sortEntries, Span<NavTilePortal> portalsBuffer)
        {
            int portalsCount = 0;
            int firstEdgeIndex = 0;

            while (firstEdgeIndex < sortEntries.Length)
            {
                int componentRoot = sortEntries[firstEdgeIndex].ComponentRoot;

                int endEdgeIndex = firstEdgeIndex + 1;

                while (endEdgeIndex < sortEntries.Length && sortEntries[endEdgeIndex].ComponentRoot == componentRoot)
                    endEdgeIndex++;

                int componentEdgeCount = endEdgeIndex - firstEdgeIndex;

                NavTileDirection direction = boundaryEdges[firstEdgeIndex].Direction;

                GetPortalBounds(boundaryEdges, firstEdgeIndex, endEdgeIndex, direction, out Vector3 start, out Vector3 end);

                NavMeshQueryPoint queryPoint = GetPortalQueryPoint(boundaryEdges, firstEdgeIndex, endEdgeIndex);

                portalsBuffer[portalsCount++] = new NavTilePortal(direction, start, end, firstEdgeIndex, componentEdgeCount, queryPoint);

                firstEdgeIndex = endEdgeIndex;
            }

            return portalsCount;
        }

        private static NavMeshQueryPoint GetPortalQueryPoint(NavTileBoundaryEdge[] boundaryEdges, int firstEdgeIndex, int endEdgeIndex)
        {
            int bestEdgeIndex = firstEdgeIndex;
            float bestLengthSquared = -1f;

            for (int i = firstEdgeIndex; i < endEdgeIndex; i++)
            {
                NavTileBoundaryEdge edge = boundaryEdges[i];

                float lengthSquared = Vector3.DistanceSquared(edge.Start, edge.End);

                if (lengthSquared <= bestLengthSquared)
                    continue;

                bestLengthSquared = lengthSquared;
                bestEdgeIndex = i;
            }

            NavTileBoundaryEdge anchorEdge = boundaryEdges[bestEdgeIndex];

            Vector3 anchorPosition = (anchorEdge.Start + anchorEdge.End) * 0.5f;

            return new NavMeshQueryPoint(anchorEdge.TriangleIndex, anchorPosition);
        }

        private static void GetPortalBounds(NavTileBoundaryEdge[] boundaryEdges, int firstEdgeIndex, int endEdgeIndex, NavTileDirection direction, out Vector3 start, out Vector3 end)
        {
            start = default;
            end = default;

            float minCoordinate = float.PositiveInfinity;
            float maxCoordinate = float.NegativeInfinity;

            for (int i = firstEdgeIndex; i < endEdgeIndex; i++)
            {
                NavTileBoundaryEdge edge = boundaryEdges[i];

                UpdatePortalBounds(edge.Start, direction, ref minCoordinate, ref maxCoordinate, ref start, ref end);
                UpdatePortalBounds(edge.End, direction, ref minCoordinate, ref maxCoordinate, ref start, ref end);
            }
        }

        private static void UpdatePortalBounds(Vector3 position, NavTileDirection direction, ref float minCoordinate, ref float maxCoordinate, ref Vector3 start, ref Vector3 end)
        {
            float coordinate = GetAlongCoordinate(direction, position);

            if (coordinate < minCoordinate || (coordinate == minCoordinate && position.Y < start.Y))
            {
                minCoordinate = coordinate;
                start = position;
            }

            if (coordinate > maxCoordinate || (coordinate == maxCoordinate && position.Y > end.Y))
            {
                maxCoordinate = coordinate;
                end = position;
            }
        }

        private static void ReorderBoundaryEdges(NavTileBoundaryEdge[] boundaryEdges, Span<EdgeSortEntry> sortEntries, NavTileBoundaryEdge[] sortedEdgesBuffer)
        {
            for (int i = 0; i < sortEntries.Length; i++)
            {
                int originalIndex = sortEntries[i].OriginalEdgeIndex;
                sortedEdgesBuffer[i] = boundaryEdges[originalIndex];
            }

            sortedEdgesBuffer.AsSpan(0, sortEntries.Length).CopyTo(boundaryEdges);
        }

        private static void BuildSortEntries(NavTileBoundaryEdge[] boundaryEdges, Span<int> parents, Span<EdgeSortEntry> result)
        {
            for (int i = 0; i < boundaryEdges.Length; i++)
            {
                NavTileBoundaryEdge edge = boundaryEdges[i];

                float startCoordinate = GetAlongCoordinate(edge.Direction, edge.Start);
                float endCoordinate = GetAlongCoordinate(edge.Direction, edge.End);

                float minCoordinate = MathF.Min(startCoordinate, endCoordinate);
                float minHeight = MathF.Min(edge.Start.Y, edge.End.Y);

                result[i] = new EdgeSortEntry(FindRoot(parents, i), i, minCoordinate, minHeight);
            }
        }

        private static float GetAlongCoordinate(NavTileDirection direction, Vector3 position)
        {
            return direction switch
            {
                NavTileDirection.North => position.X,
                NavTileDirection.South => position.X,
                NavTileDirection.East => position.Z,
                NavTileDirection.West => position.Z,
                _ => throw new ArgumentOutOfRangeException(nameof(direction))
            };
        }

        private static void ConnectBoundaryEdges(Span<BoundaryEndpoint> endpoints, Span<int> parents)
        {
            for (int i = 0; i < endpoints.Length; i++)
            {
                BoundaryEndpoint current = endpoints[i];

                for (int j = i + 1; j < endpoints.Length; j++)
                {
                    BoundaryEndpoint next = endpoints[j];

                    if (next.Direction != current.Direction)
                        break;

                    if (next.AlongCoordinate - current.AlongCoordinate > ConnectionEpsilon)
                        break;

                    if (MathF.Abs(next.Position.Y - current.Position.Y) > ConnectionEpsilon)
                        continue;

                    if (Vector3.DistanceSquared(current.Position, next.Position) > ConnectionEpsilonSquared)
                        continue;

                    Union(parents, current.EdgeIndex, next.EdgeIndex);
                }
            }
        }

        private static void Union(Span<int> parents, int first, int second)
        {
            int firstRoot = FindRoot(parents, first);
            int secondRoot = FindRoot(parents, second);

            if (firstRoot == secondRoot)
                return;

            parents[secondRoot] = firstRoot;
        }

        private static int FindRoot(Span<int> parents, int index)
        {
            int root = index;

            while (parents[root] != root)
                root = parents[root];

            while (parents[index] != index)
            {
                int next = parents[index];
                parents[index] = root;
                index = next;
            }

            return root;
        }

        private static void InitializeEndpoints(NavTileBoundaryEdge[] boundaryEdges, Span<BoundaryEndpoint> endpoints, Span<int> parents)
        {
            for (int i = 0; i < boundaryEdges.Length; i++)
            {
                NavTileBoundaryEdge edge = boundaryEdges[i];

                parents[i] = i;

                endpoints[i * 2] = new BoundaryEndpoint(edge.Direction, edge.Start, i);
                endpoints[i * 2 + 1] = new BoundaryEndpoint(edge.Direction, edge.End, i);
            }
        }
    }
}
