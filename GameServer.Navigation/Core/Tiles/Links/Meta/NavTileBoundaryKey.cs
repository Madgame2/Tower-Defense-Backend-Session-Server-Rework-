using GameServer.Navigation.Core.Tiles.Meta;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Core.Tiles.Links.Meta
{
    public enum NavTileBoundaryAxis : byte
    {
        X,
        Z
    }

    public readonly record struct NavTileBoundaryKey(
        NavTileCoordinates FirstTile,
        NavTileBoundaryAxis Axis)
    {
        public NavTileCoordinates SecondTile => Axis switch
        {
            NavTileBoundaryAxis.X =>
                new NavTileCoordinates(FirstTile.X + 1, FirstTile.Z),

            NavTileBoundaryAxis.Z =>
                new NavTileCoordinates(FirstTile.X, FirstTile.Z + 1),

            _ => throw new ArgumentOutOfRangeException()
        };

        public static NavTileBoundaryKey Create(
            NavTileCoordinates tile,
            NavTileDirection direction)
        {
            return direction switch
            {
                NavTileDirection.West =>
                    new NavTileBoundaryKey(
                        new NavTileCoordinates(tile.X - 1, tile.Z),
                        NavTileBoundaryAxis.X),

                NavTileDirection.East =>
                    new NavTileBoundaryKey(
                        tile,
                        NavTileBoundaryAxis.X),

                NavTileDirection.South =>
                    new NavTileBoundaryKey(
                        new NavTileCoordinates(tile.X, tile.Z - 1),
                        NavTileBoundaryAxis.Z),

                NavTileDirection.North =>
                    new NavTileBoundaryKey(
                        tile,
                        NavTileBoundaryAxis.Z),

                _ => throw new ArgumentOutOfRangeException(nameof(direction))
            };

        }
    }
}