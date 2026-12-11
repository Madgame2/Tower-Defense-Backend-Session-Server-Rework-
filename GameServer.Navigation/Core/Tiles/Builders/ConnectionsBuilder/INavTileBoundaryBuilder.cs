using GameServer.Navigation.Core.Tiles.Links.Meta;
using GameServer.Navigation.Core.Tiles.Links.Models;
using GameServer.Navigation.Core.Tiles.Meta;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Core.Tiles.Builders.ConnectionsBuilder
{
    public interface INavTileBoundaryBuilder
    {
        NavPortalConnection[] Build(
            NavTileMetadata firstMetadata,
            NavTileMetadata secondMetadata,
            NavTileBoundaryAxis axis);
    }
}
