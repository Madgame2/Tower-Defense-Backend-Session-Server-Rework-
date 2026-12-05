using GameServer.Contracts.Enums;
using GameServer.Contracts.interfaces;
using GameServer.Contracts.ServerMessages.Navigation.NavTile;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Contracts.ServerMessages
{
    public struct NavTilePayload 
    {
        public float CoordinateX;
        public float CoordinateZ;

        public int TileState;

        public NavTileVertex[] Vertices;
        public NavTileTriangle[] Triangles;

        public NavTileRegion[] Regions;
        public NavTileConnection[] Connections;
    }
}
