using GameServer.Navigation.Core.Tiles.Meta;
using GameServer.Navigation.NavigationMesh;
using GameServer.Navigation.NavigationMesh.Query;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Core.Tools.PortalConnectionBuilder
{
    internal class NavTilePortalConnectionBuilder
    {
        public static int Build(NavMesh navMesh,ReadOnlySpan<NavTilePortal> portals, NavMeshQuery query, Span<NavTilePortalConnection> result)
        {
            ArgumentNullException.ThrowIfNull(query);

            int maxConnectionCount = checked((int)((long)portals.Length * (portals.Length - 1)));

            if (result.Length < maxConnectionCount)
                throw new ArgumentException("Connection buffer is too small.", nameof(result));

            int connectionCount = 0;

            for (int fromPortalIndex = 0; fromPortalIndex < portals.Length; fromPortalIndex++)
            {
                NavTilePortal fromPortal = portals[fromPortalIndex];

                for (int toPortalIndex = 0; toPortalIndex < portals.Length; toPortalIndex++)
                {
                    if (fromPortalIndex == toPortalIndex)
                        continue;

                    NavTilePortal toPortal = portals[toPortalIndex];

                    if (!query.TryCalculatePathCost(navMesh, fromPortal.QueryPoint, toPortal.QueryPoint, out float cost))
                        continue;

                    if (!float.IsFinite(cost) || cost < 0f)
                        throw new InvalidOperationException("NavMeshQuery returned an invalid path cost.");

                    result[connectionCount++] = new NavTilePortalConnection(fromPortalIndex, toPortalIndex, cost);
                }
            }

            return connectionCount;
        }

    }
}
