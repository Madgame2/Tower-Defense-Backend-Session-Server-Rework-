using GameServer.Navigation.Core.Tiles.Meta;
using GameServer.Navigation.NavMesh;
using GameServer.Navigation.NavMesh.Data;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.Core.Tiles
{
    internal struct NavigationTile
    {
        public Vector2 Coordinates;
        public NavigationTileState TileState { get; }
        public NavMeshData NacMesh {  get; }
    }
}
