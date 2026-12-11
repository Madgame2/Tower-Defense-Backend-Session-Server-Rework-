using GameServer.Navigation.Core.Tiles.Meta;
using GameServer.Navigation.NavigationMesh;
using GameServer.Navigation.NavigationMesh.Query;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Core.Tiles.Builders.Models
{
    public struct NavTileBuildResult
    {
        public NavMesh navMesh;
        public NavMeshQuery query;
        public NavTileMetadata metadata ;
        public NavigationTileBounds tileBounds;

        public NavTileBuildResult(NavMesh navMesh, NavMeshQuery query, NavigationTileBounds tileBounds) : this()
        {
            this.navMesh = navMesh;
            this.query = query;
            this.tileBounds = tileBounds;
        }

        public NavTileBuildResult(NavMesh navMesh, NavMeshQuery query, NavTileMetadata metaData, NavigationTileBounds tileBounds) : this()
        {
            this.navMesh = navMesh;
            this.query = query;
            this.tileBounds = tileBounds;
            this.metadata = metaData;
        }
    }
}
