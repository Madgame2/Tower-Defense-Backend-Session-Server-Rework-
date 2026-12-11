using GameServer.Domain.Services.Navigation.Models;
using GameServer.Navigation.Core.Tiles.Meta;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Core.Tiles.Factory.imp
{
    internal class NavTileFactory : INavTileFactory
    {
        public NavigationTile Create(NavTileCoordinates coordinates, NavigationTileBounds bounds)
        {
            return new NavigationTile(coordinates, bounds);
        }
    }
}
