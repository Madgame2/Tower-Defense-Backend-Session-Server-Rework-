using GameServer.Navigation.Agent.Tools.AgentProcessor;
using GameServer.Navigation.Builder;
using GameServer.Navigation.Builder.Interfaces;
using GameServer.Navigation.Builder.Staps.Regions;
using GameServer.Navigation.Builder.Staps.Regions.Alghoritms;
using GameServer.Navigation.Builder.Staps.Regions.Alghoritms.Base;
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
            services.AddSingleton<NavigatioAgentProcessor>();

            services.AddSingleton<ConnectedHeightfieldRegionBuilder>();
            services.AddSingleton<IRegionPartitioner, MonotoneRegionPartitioner>();
            services.AddSingleton<INavMeshBuildPipline, NavMeshBuildPipeline>();
        }
    }
}
