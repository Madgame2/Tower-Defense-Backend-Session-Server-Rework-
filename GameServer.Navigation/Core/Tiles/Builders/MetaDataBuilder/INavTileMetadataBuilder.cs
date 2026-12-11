using GameServer.Navigation.Core.Tiles.Meta;
using GameServer.Navigation.NavigationMesh;
using GameServer.Navigation.NavigationMesh.Query;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Core.Tiles.Builders.MetaDataBuilder
{
    public interface INavTileMetadataBuilder
    {
        NavTileMetadata Build(NavMesh navMesh, NavMeshQuery query, NavigationTileBounds tileBounds);
    }
}
