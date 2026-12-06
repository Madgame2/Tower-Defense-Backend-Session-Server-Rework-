using GameServer.Domain.Services.Navigation.Models;
using GameServer.Navigation.Core.Tiles.Meta;
using GameServer.Navigation.NavigationMesh;
using GameServer.Navigation.NavigationMesh.Query;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;


namespace GameServer.Navigation.Core.Tiles
{
    public class NavigationTile: INavigatonTile
    {
        public Vector2 Coordinates;
        public NavigationTileState TileState { get; set; }
        public NavMesh NavMesh { get; init; }

        public NavMeshQuery Query { get; }

        public NavigationTile(Vector2 coordinates, NavigationTileState tileState, NavMesh navMesh)
        {
            Coordinates = coordinates;
            TileState = tileState;
            NavMesh = navMesh;
            Query = new NavMeshQuery(navMesh);

        }
    }
}
