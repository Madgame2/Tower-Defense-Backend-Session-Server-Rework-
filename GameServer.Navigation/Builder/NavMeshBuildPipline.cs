using GameServer.Navigation.Builder.Interfaces;
using GameServer.Navigation.Builder.Staps.CompactHeightfieldGeneration;
using GameServer.Navigation.Builder.Staps.Connectivity;
using GameServer.Navigation.Builder.Staps.CountourGeneration;
using GameServer.Navigation.Builder.Staps.Regions;
using GameServer.Navigation.Builder.Staps.Treangulate;
using GameServer.Navigation.Builder.Staps.Treangulate.Models;
using GameServer.Navigation.Builder.Staps.Voxelization;
using GameServer.Navigation.Builder.Staps.Voxelization.Meta;
using GameServer.Navigation.Core.Input;
using GameServer.Navigation.NavigationMesh.Data;
using System;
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
            var rasterizedData =
                HeightfieldRasterizer.Rasterize(
                    chunkData,
                    _voxelizationSettings);

            try
            {
                var compactData =
                    CompactHeightfieldBuilder.Build(rasterizedData);

                try
                {
                    var connectedData =
                        CompactHeightfieldConnectivityBuilder.Build(
                            compactData);

                    try
                    {
                        var regionsData =
                            _regionBuilder.Build(connectedData);

                        try
                        {
                            var contoursData =
                                CountourGenerator.Build(
                                    connectedData,
                                    regionsData);

                            try
                            {
                                var navMeshMap =
                                    NavMeshTriangulator.Build(contoursData);

                                try
                                {
                                    return ConvertToNavMeshData(navMeshMap);
                                }
                                finally
                                {
                                    navMeshMap.Dispose();
                                }
                            }
                            finally
                            {
                                contoursData.Dispose();
                            }
                        }
                        finally
                        {
                            regionsData.Dispose();
                        }
                    }
                    finally
                    {
                        connectedData.Dispose();
                    }
                }
                finally
                {
                    compactData.Dispose();
                }
            }
            finally
            {
                rasterizedData.Dispose();
            }
        }

        private static NavMeshData ConvertToNavMeshData(NavMeshMap navMeshMap)
        {
            return navMeshMap.DetachData();
        }
    }
}
