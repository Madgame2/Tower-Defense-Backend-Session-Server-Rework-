using GameServer.Navigation.Core.Tiles.Links.Meta;
using GameServer.Navigation.Core.Tiles.Links.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Core.Tiles.Links
{
    public sealed class NavTileBoundary
    {
        private readonly object _sync = new();

        public NavTileBoundaryKey Key { get; }


        public NavTileBoundaryState State { get; private set; }

        public int FirstTileRevision { get; private set; }

        public int SecondTileRevision { get; private set; }

        public NavPortalConnection[] Connections { get; private set; }
            = Array.Empty<NavPortalConnection>();

        public int ConnectionCount => Connections.Length;

        public NavTileBoundary(NavTileBoundaryKey key)
        {
            Key = key;
            State = NavTileBoundaryState.WaitingForTiles;
        }

        public bool TryBeginBuild()
        {
            lock (_sync)
            {
                if (State == NavTileBoundaryState.Building)
                    return false;

                State = NavTileBoundaryState.Building;
                Connections = Array.Empty<NavPortalConnection>();

                return true;
            }
        }

        public void ApplyBuildResult(
    NavPortalConnection[] connections,
    int firstTileRevision,
    int secondTileRevision)
        {
            ArgumentNullException.ThrowIfNull(connections);

            lock (_sync)
            {
                Connections = connections;

                FirstTileRevision = firstTileRevision;
                SecondTileRevision = secondTileRevision;

                State = connections.Length > 0
                    ? NavTileBoundaryState.Connected
                    : NavTileBoundaryState.Blocked;
            }
        }

        public void SetWaitingForTiles()
        {
            lock (_sync)
            {
                State = NavTileBoundaryState.WaitingForTiles;
                Connections = Array.Empty<NavPortalConnection>();
            }
        }
    }
}
