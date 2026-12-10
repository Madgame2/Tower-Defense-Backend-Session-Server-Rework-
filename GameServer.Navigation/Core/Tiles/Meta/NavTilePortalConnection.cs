using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Core.Tiles.Meta
{
    public readonly struct NavTilePortalConnection
    {
        public int FromPortalIndex { get; }
        public int ToPortalIndex { get; }

        public float Cost { get; }

        public NavTilePortalConnection(int fromPortalIndex, int toPortalIndex, float cost)
        {
            FromPortalIndex = fromPortalIndex;
            ToPortalIndex = toPortalIndex;
            Cost = cost;
        }
    }
}
