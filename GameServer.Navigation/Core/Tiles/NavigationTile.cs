using GameServer.Domain.Services.Navigation.Models;
using GameServer.Navigation.Core.Tiles.Meta;
using GameServer.Navigation.NavigationMesh;
using GameServer.Navigation.NavigationMesh.Query;
using GameServer.Navigation.NavigationMesh.Query.Exceptions;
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

        public void GetPath(Vector3 from, Vector3 to, Span<Vector3> result, out int count)
        {
            if (!Query.TryGetPath(from, to, out var navMeshPath))
                throw new NoPathException();

            using (navMeshPath)
            {
                ReadOnlySpan<Vector3> corners = navMeshPath.Corners;

                if (result.Length < corners.Length)
                    throw new ArgumentException("Result buffer is too small.", nameof(result));

                corners.CopyTo(result);
                count = corners.Length;
            }

        }
    }
}
