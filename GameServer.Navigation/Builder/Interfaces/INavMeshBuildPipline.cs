using GameServer.Navigation.Builder.Staps.CountourGeneration.SnapShot;
using GameServer.Navigation.Core.Input;
using GameServer.Navigation.NavigationMesh.Data;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.Interfaces
{
    public interface INavMeshBuildPipline
    {
        NavMeshData CreateNavMeshData(NavigationChunkData chunkData);

        NavigationContoursSnapshot CreateContoursSnapshot(NavigationChunkData chunkData);
    }
}
