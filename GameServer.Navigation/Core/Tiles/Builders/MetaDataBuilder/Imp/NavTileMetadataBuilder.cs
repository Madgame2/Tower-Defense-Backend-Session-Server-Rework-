using GameServer.Navigation.Core.Tiles.Links.Models;
using GameServer.Navigation.Core.Tiles.Meta;
using GameServer.Navigation.Core.Tools.BoundaryExtractor;
using GameServer.Navigation.Core.Tools.PortalBuilder;
using GameServer.Navigation.Core.Tools.PortalConnectionBuilder;
using GameServer.Navigation.NavigationMesh;
using GameServer.Navigation.NavigationMesh.Data;
using GameServer.Navigation.NavigationMesh.Query;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.Core.Tiles.Builders.MetaDataBuilder.Imp
{

    using System;
    using System.Buffers;

    internal sealed class NavTileMetadataBuilder : INavTileMetadataBuilder
    {
        public NavTileMetadata Build(NavMesh navMesh, NavMeshQuery query, NavigationTileBounds tileBounds)
        {
            ArgumentNullException.ThrowIfNull(navMesh);
            ArgumentNullException.ThrowIfNull(query);

            int maxEdgeCount = checked(navMesh.TriangleCount * 3);

            if (maxEdgeCount == 0)
                return new NavTileMetadata();

            NavTileBoundaryEdge[] edgesBuffer = ArrayPool<NavTileBoundaryEdge>.Shared.Rent(maxEdgeCount);
            NavTilePortal[]? portalsBuffer = null;
            NavTilePortalConnection[]? connectionsBuffer = null;

            try
            {
                int edgeCount = NavTileBoundaryEdgeExtractor.Extract(navMesh, tileBounds, edgesBuffer.AsSpan(0, maxEdgeCount));

                if (edgeCount == 0)
                    return new NavTileMetadata();

                NavTileBoundaryEdge[] allBoundaryEdges = new NavTileBoundaryEdge[edgeCount];
                edgesBuffer.AsSpan(0, edgeCount).CopyTo(allBoundaryEdges);

                portalsBuffer = ArrayPool<NavTilePortal>.Shared.Rent(edgeCount);

                int portalCount = NavTilePortalBuilder.Build(allBoundaryEdges, portalsBuffer.AsSpan(0, edgeCount));

                if (portalCount < 0 || portalCount > edgeCount)
                    throw new InvalidOperationException("NavTilePortalBuilder returned an invalid portal count.");

                NavTilePortal[] allPortals = new NavTilePortal[portalCount];
                portalsBuffer.AsSpan(0, portalCount).CopyTo(allPortals);

                if (portalCount < 2)
                    return new NavTileMetadata(allBoundaryEdges, edgeCount, allPortals, portalCount, Array.Empty<NavTilePortalConnection>(), 0);

                int maxConnectionCount = checked(portalCount * (portalCount - 1));

                connectionsBuffer = ArrayPool<NavTilePortalConnection>.Shared.Rent(maxConnectionCount);

                int connectionCount = NavTilePortalConnectionBuilder.Build(navMesh, allPortals, query, connectionsBuffer.AsSpan(0, maxConnectionCount));

                if (connectionCount < 0 || connectionCount > maxConnectionCount)
                    throw new InvalidOperationException("NavTilePortalConnectionBuilder returned an invalid connection count.");

                NavTilePortalConnection[] allConnections = new NavTilePortalConnection[connectionCount];
                connectionsBuffer.AsSpan(0, connectionCount).CopyTo(allConnections);

                return new NavTileMetadata(allBoundaryEdges, edgeCount, allPortals, portalCount, allConnections, connectionCount);
            }
            finally
            {
                ArrayPool<NavTileBoundaryEdge>.Shared.Return(edgesBuffer);

                if (portalsBuffer is not null)
                    ArrayPool<NavTilePortal>.Shared.Return(portalsBuffer);

                if (connectionsBuffer is not null)
                    ArrayPool<NavTilePortalConnection>.Shared.Return(connectionsBuffer);
            }
        }
    }
}

