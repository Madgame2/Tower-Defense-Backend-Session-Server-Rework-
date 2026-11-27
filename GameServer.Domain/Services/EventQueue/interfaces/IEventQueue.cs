using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Domain.Services.EventQueue.interfaces
{
    public interface IEventQueue { }

    public interface IEventQueue<T> : IEventQueue where T: struct
    {
        int Count { get; }

        void Enqueue(in T eventData);

        int Drain(Span<T> destination);
    }
}
