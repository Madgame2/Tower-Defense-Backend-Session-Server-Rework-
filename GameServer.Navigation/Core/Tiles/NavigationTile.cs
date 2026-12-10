using GameServer.Domain.Services.Navigation.Models;
using GameServer.Navigation.Core.Tiles.Builders.MetaDataBuilder;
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
        private readonly INavTileMetadataBuilder _metadataBuilder;

        public Vector2 Coordinates { get; }

        public NavigationTileState TileState { get; private set; }

        public NavMesh NavMesh { get; private set; }
        public NavMeshQuery Query { get; private set; }
        public NavTileMetadata Metadata { get; private set; }
        public NavigationTileBounds TileBounds { get; private set; }

        public int Revision { get; private set; }

        public NavigationTile(Vector2 coordinates, INavTileMetadataBuilder metadataBuilder, NavigationTileBounds tileBounds)
        {
            Coordinates = coordinates;
            _metadataBuilder = metadataBuilder;
            TileState = NavigationTileState.NotGenerated;
            TileBounds = tileBounds;
        }

        public void UpdateNavMesh(NavMesh navMesh)
        {
            TileState = NavigationTileState.Generationg;

            try
            {
                var query = new NavMeshQuery(navMesh);
                var metadata = _metadataBuilder.Build(navMesh, query);

                NavMesh = navMesh;
                Query = query;
                Metadata = metadata;

                Revision++;
                TileState = NavigationTileState.Ready;
            }
            catch
            {
                TileState = NavigationTileState.Dirty;
                throw;
            }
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
