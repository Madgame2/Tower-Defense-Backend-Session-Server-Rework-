using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Contracts.ServerMessages.Navigation.NavTile
{
    public struct NavTileRegion
    {
        public int RegionId;
        public int FirstTriangle;
        public int TriangleCount;
    }
}
