using GameServer.RpcControllers.DebugControllers;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Application.RpcControllers.RoutersExtentionsMethods
{
    public static class RoutersExtentionsMethods
    {
        public static void AddWsRpcMethods(this IServiceCollection serviceProvider)
        {
            serviceProvider.AddSingleton<InitConnectionController>();

#if DEBUG
            serviceProvider.AddSingleton<DebugNavMeshController>();
#endif
        }
    }
}
