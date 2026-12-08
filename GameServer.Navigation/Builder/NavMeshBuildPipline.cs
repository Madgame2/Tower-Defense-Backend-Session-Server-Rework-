using GameServer.Navigation._TEMP;
using GameServer.Navigation.Builder.Interfaces;
using GameServer.Navigation.Builder.Staps.CompactHeightfieldGeneration;
using GameServer.Navigation.Builder.Staps.CompactHeightfieldGeneration.Models;
using GameServer.Navigation.Builder.Staps.Connectivity;
using GameServer.Navigation.Builder.Staps.Connectivity.Meta;
using GameServer.Navigation.Builder.Staps.Connectivity.models;
using GameServer.Navigation.Builder.Staps.CountourGeneration;
using GameServer.Navigation.Builder.Staps.CountourGeneration.Models;
using GameServer.Navigation.Builder.Staps.CountourGeneration.SnapShot;
using GameServer.Navigation.Builder.Staps.Regions;
using GameServer.Navigation.Builder.Staps.Treangulate;
using GameServer.Navigation.Builder.Staps.Treangulate.Models;
using GameServer.Navigation.Builder.Staps.Voxelization;
using GameServer.Navigation.Builder.Staps.Voxelization.Meta;
using GameServer.Navigation.Builder.Staps.Voxelization.Models;
using GameServer.Navigation.Core.Input;
using GameServer.Navigation.NavigationMesh.Data;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder
{
    internal class NavMeshBuildPipeline : INavMeshBuildPipline
    {
        private VoxelizationSettings _voxelizationSettings;
        private ConnectedHeightfieldRegionBuilder _regionBuilder;

        public NavMeshBuildPipeline(
            VoxelizationSettings voxelizationSettings,
            ConnectedHeightfieldRegionBuilder regionBuilder)
        {
            _voxelizationSettings = voxelizationSettings;
            _regionBuilder = regionBuilder;
        }

        public NavMeshData CreateNavMeshData(NavigationChunkData chunkData)
        {
            return ExecuteUntilContours(chunkData, contoursData =>
            {
                var navMeshMap = NavMeshTriangulator.Build(contoursData);

                try
                {
                    return ConvertToNavMeshData(navMeshMap);
                }
                finally
                {
                    navMeshMap.Dispose();
                }
            });
        }

        private static NavMeshData ConvertToNavMeshData(NavMeshMap navMeshMap)
        {
            return navMeshMap.DetachData();
        }

        public NavigationContoursSnapshot CreateContoursSnapshot(NavigationChunkData chunkData)
        {
            return ExecuteUntilContours(
                    chunkData,
                    NavigationContoursSnapshotFactory.Create);
        }

        private T ExecuteUntilContours<T>(
    NavigationChunkData chunkData,
    Func<ContoursMap, T> resultFactory)
        {
            using var rasterizedData =
                HeightfieldRasterizer.Rasterize(
                    chunkData,
                    _voxelizationSettings);

            using var compactData =
                CompactHeightfieldBuilder.Build(rasterizedData);

            using var connectedData =
                CompactHeightfieldConnectivityBuilder.Build(compactData);


            using var regionsData =
                _regionBuilder.Build(connectedData);


            using var contoursData = CountourGenerator.Build(
                  connectedData,
                  regionsData);

            return resultFactory(contoursData);
        }
    }
}
