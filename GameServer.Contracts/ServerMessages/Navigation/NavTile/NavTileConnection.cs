using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Contracts.ServerMessages.Navigation.NavTile
{
    public struct NavTileConnection
    {
        public int TriangleA;
        public int EdgeA;

        public int TriangleB;
        public int EdgeB;
    }
}
