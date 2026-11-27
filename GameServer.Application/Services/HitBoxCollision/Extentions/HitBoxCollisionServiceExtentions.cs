
using GameServer.Application.Services.HitBoxesColitionService.ChcekModulesRegister;
using GameServer.Application.Services.HitBoxesColitionService.ChcekModulesRegister.Interfaces;
using GameServer.Domain.Services.HitBoxColission.Interffaces;
using GameServer.GameObjectComponentsAndServices.Services.HitBoxesColitionService.CheckModules;
using GameServer.GameObjectComponentsAndServices.Services.HitBoxesColitionService.CheckModules.Base;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Application.Services.HitBoxCollision.Extentions
{
    public static class HitBoxCollisionServiceExtentions
    {
        public static IServiceCollection AddHitBoxServices(this IServiceCollection services)
        {
            services.AddSingleton<IHitBoxCollisionService, HitBoxCollisionService>();

            services.AddSingleton<ICollisionCheckStateryRegister, CollisionCheckStateryRegister>();

            services.AddSingleton<ShapesCompareModule, SphereVsSphere>();
            services.AddSingleton<ShapesCompareModule, CapsuleVsCapsule>();


            return services;
        }
    }
}
