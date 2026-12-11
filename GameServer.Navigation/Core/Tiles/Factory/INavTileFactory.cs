using GameServer.Domain.Services.Navigation.Models;
using GameServer.Navigation.Core.Input;
using GameServer.Navigation.Core.Tiles.Meta;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Core.Tiles.Factory
{
    public interface INavTileFactory
    {
        NavigationTile Create(NavTileCoordinates coordinates, NavigationTileBounds bounds);
    }
}
