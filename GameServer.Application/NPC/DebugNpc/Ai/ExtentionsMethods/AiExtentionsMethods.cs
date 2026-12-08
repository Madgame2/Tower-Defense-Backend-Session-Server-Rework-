using GameServer.Application.NPC.DebugNpc.Ai.Modules;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Application.NPC.DebugNpc.Ai.ExtentionsMethods
{
    public static class AiExtentionsMethods
    {
        public static void AddAiServices(this IServiceCollection services)
        {
            services.AddSingleton<WalkableAiModule>();
        }
    }
}
