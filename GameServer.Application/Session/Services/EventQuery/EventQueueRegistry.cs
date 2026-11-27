using GameServer.Application.Session.Services.EventQuery.Queue;
using GameServer.Domain.Services.EventQueue.EventQueueRegester.Interfaces;
using GameServer.Domain.Services.EventQueue.interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Application.Session.Services.EventQuery
{
    public sealed class EventQueueRegistry : IEventQueueRegistry
    {
        private readonly Dictionary<Type, object> _queues = new();

        public IEventQueue<T> GetQueue<T>()
            where T : struct
        {
            Type type = typeof(T);

            if (_queues.TryGetValue(type, out var queue))
                return (IEventQueue<T>)queue;

            var newQueue = new EventQueue<T>();

            _queues.Add(type, newQueue);

            return newQueue;
        }
    }
}
