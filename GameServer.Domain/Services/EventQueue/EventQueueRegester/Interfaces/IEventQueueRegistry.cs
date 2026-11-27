using GameServer.Domain.Services.EventQueue.interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Domain.Services.EventQueue.EventQueueRegester.Interfaces
{
    public interface IEventQueueRegistry
    {
        IEventQueue<T> GetQueue<T>() where T : struct;
    }
}
