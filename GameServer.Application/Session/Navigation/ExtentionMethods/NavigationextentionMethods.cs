using GameServer.Application.Session.Navigation.Agents;
using GameServer.Application.Session.Navigation.Convertors;
using GameServer.Domain.Services.Navigation;
using GameServer.Navigation.Builder;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Voxelization.Meta;
using GameServer.Navigation.Core.ExtentionsMethods;
using GameServer.Navigation.Core.World;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Application.Session.Navigation.ExtentionMethods
{
    public static class NavigationextentionMethods
    {
        public static IServiceCollection AddNavigationService(
            this IServiceCollection services)
        {
            services.AddSingleton(
                typeof(VoxelizationSettings),
                _ => new VoxelizationSettings(0.25f, 0.1f));

            services.AddNavLibCoreServices();

            services.AddSingleton<NavigationChunkDataConverter>();

            services.AddTransient<NavigationWorld>();

            services.AddTransient<INavigationWorld>(sp =>
                sp.GetRequiredService<NavigationWorld>());

            //services.AddSingleton<StatelessNavAgent>();

            return services;
        }
    }
}
