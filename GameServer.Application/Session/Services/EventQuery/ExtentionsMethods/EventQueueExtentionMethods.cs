using GameServer.Domain.Services.EventQueue.EventQueueRegester.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Application.Session.Services.EventQuery.ExtentionsMethods
{
    public static class EventQueueExtentionMethods
    {
        public static void AddEventQueueService(this IServiceCollection services)
        {
            services.AddTransient<IEventQueueRegistry, EventQueueRegistry>();
        }
    }
}
