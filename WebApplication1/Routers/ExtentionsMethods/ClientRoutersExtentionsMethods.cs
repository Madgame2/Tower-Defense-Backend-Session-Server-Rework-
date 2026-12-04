using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Application.Routers.ExtentionsMethods
{
    public static class ClientRoutersExtentionsMethods
    {
        public static void AddClientRouters(this IServiceCollection services)
        {
            services.AddTransient<DefaultPlayerRouter>();
            services.AddTransient<DebugPlayerRouter>();
        }
    }
}
