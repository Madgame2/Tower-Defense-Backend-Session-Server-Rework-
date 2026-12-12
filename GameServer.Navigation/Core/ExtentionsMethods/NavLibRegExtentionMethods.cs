using GameServer.Navigation.Agent.Tools.AgentProcessor;
using GameServer.Navigation.Builder.NavMeshBuilder;
using GameServer.Navigation.Builder.NavMeshBuilder.Interfaces;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Regions;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Regions.Alghoritms;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Regions.Alghoritms.Base;
using GameServer.Navigation.Core.Tiles.Builders.ConnectionsBuilder;
using GameServer.Navigation.Core.Tiles.Builders.ConnectionsBuilder.imp;
using GameServer.Navigation.Core.Tiles.Builders.MetaDataBuilder;
using GameServer.Navigation.Core.Tiles.Builders.MetaDataBuilder.Imp;
using GameServer.Navigation.Core.Tiles.Factory;
using GameServer.Navigation.Core.Tiles.Factory.imp;
using GameServer.Navigation.NavigationMesh.Query;
using GameServer.Navigation.NavigationMesh.Query.PathFinder;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Core.ExtentionsMethods
{
    public static class NavLibRegExtentionMethods
    {
        public static void AddNavLibCoreServices(this IServiceCollection services)
        {
            services.AddSingleton<INavTileMetadataBuilder, NavTileMetadataBuilder>();
            services.AddSingleton<INavTileBoundaryBuilder, NavTileBoundaryBuilder>();
            services.AddSingleton<INavTileFactory, NavTileFactory>();

           //services.AddSingleton<NavigatioAgentProcessor>();
            services.AddSingleton<NavMeshQuery>();
            services.AddSingleton<INavMeshPathFinder,NavMeshPathfinder>();

            services.AddSingleton<ConnectedHeightfieldRegionBuilder>();
            services.AddSingleton<IRegionPartitioner, MonotoneRegionPartitioner>();
            services.AddSingleton<INavMeshBuildPipline, NavMeshBuildPipeline>();
        }
    }
}
