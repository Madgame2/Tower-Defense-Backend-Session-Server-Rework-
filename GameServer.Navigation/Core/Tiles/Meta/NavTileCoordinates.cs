using GameServer.Navigation.Core.Tiles.Links;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.Core.Tiles.Meta
{
    public readonly struct NavTileCoordinates
    {
        public readonly int X;
        public readonly int Z;

        public NavTileCoordinates(int x, int z) : this()
        {
            X = x;
            Z = z;
        }

        public Vector2 ToVector()
        {
            return new Vector2(X, Z);
        }
    }
}
