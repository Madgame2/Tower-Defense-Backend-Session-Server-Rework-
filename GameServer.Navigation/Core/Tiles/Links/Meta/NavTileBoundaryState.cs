using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Core.Tiles.Links.Meta
{
    public enum NavTileBoundaryState : byte
    {
        WaitingForTiles,
        Building,
        Connected,
        Blocked
    }
}
