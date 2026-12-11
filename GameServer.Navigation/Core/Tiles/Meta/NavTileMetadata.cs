using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Core.Tiles.Meta
{
    public sealed class NavTileMetadata
    {
        public NavigationTileBounds TileBounds { get; }

        public NavTileBoundaryEdge[] BoundaryEdges { get; }
        public int BoundaryEdgeCount { get; }

        public NavTilePortal[] Portals { get; }
        public int PortalCount { get; }

        public NavTilePortalConnection[] PortalConnections { get; }
        public int PortalConnectionCount { get; }

        public NavTileMetadata() : this(Array.Empty<NavTileBoundaryEdge>(), 0, Array.Empty<NavTilePortal>(), 0, Array.Empty<NavTilePortalConnection>(), 0)
        {
        }

        public NavTileMetadata(NavTileBoundaryEdge[] boundaryEdges, int boundaryEdgeCount, NavTilePortal[] portals, int portalCount, NavTilePortalConnection[] portalConnections, int portalConnectionCount)
        {
            ArgumentNullException.ThrowIfNull(boundaryEdges);
            ArgumentNullException.ThrowIfNull(portals);
            ArgumentNullException.ThrowIfNull(portalConnections);

            if ((uint)boundaryEdgeCount > (uint)boundaryEdges.Length)
                throw new ArgumentOutOfRangeException(nameof(boundaryEdgeCount));

            if ((uint)portalCount > (uint)portals.Length)
                throw new ArgumentOutOfRangeException(nameof(portalCount));

            if ((uint)portalConnectionCount > (uint)portalConnections.Length)
                throw new ArgumentOutOfRangeException(nameof(portalConnectionCount));

            BoundaryEdges = boundaryEdges;
            BoundaryEdgeCount = boundaryEdgeCount;

            Portals = portals;
            PortalCount = portalCount;

            PortalConnections = portalConnections;
            PortalConnectionCount = portalConnectionCount;
        }
    }
}
