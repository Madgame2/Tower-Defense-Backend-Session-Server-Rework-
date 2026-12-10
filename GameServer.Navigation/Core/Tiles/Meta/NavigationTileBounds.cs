using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.Core.Tiles.Meta
{
    public struct NavigationTileBounds
    {
        public int Size { get; }
        public Vector2 Pivot { get; }

        public NavigationTileBounds(int size, Vector2 pivot)
        {
            Size = size;
            Pivot = pivot;
        }
    }
}
