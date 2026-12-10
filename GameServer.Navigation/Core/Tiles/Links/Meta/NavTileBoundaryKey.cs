using GameServer.Navigation.Core.Tiles.Meta;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Core.Tiles.Links.Meta
{
    public readonly record struct NavTileBoundaryKey(NavTileCoordinates Tile, NavTileDirection Direction)
    {
        public static NavTileBoundaryKey Create(NavTileCoordinates tile, NavTileDirection direction)
        {
            return direction switch
            {
                NavTileDirection.West => new NavTileBoundaryKey(new NavTileCoordinates(tile.X - 1, tile.Z), NavTileDirection.East),
                NavTileDirection.South => new NavTileBoundaryKey(new NavTileCoordinates(tile.X, tile.Z - 1), NavTileDirection.North),
                NavTileDirection.East => new NavTileBoundaryKey(tile, NavTileDirection.East),
                NavTileDirection.North => new NavTileBoundaryKey(tile, NavTileDirection.North),
                _ => throw new ArgumentOutOfRangeException(nameof(direction))
            };
        }
    }
}