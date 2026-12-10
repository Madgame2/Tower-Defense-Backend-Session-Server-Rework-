using GameServer.Navigation.Core.Tiles.Links.Meta;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Core.Tiles.Links
{
    public sealed class NavTileBoundary
    {
        public NavTileBoundaryState State { get; private set; }

        public NavPortalConnection[] Connections { get; private set; } = Array.Empty<NavPortalConnection>();
    }
}
