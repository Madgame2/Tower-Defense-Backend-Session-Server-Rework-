using GameServer.Application.Messaging;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Application.Interfaces
{
    public delegate Task WsMessageDelegate(WsMessageContext messageContext);


    public interface IWsRouter
    {
        Task HandleAsync(WsMessageContext ctx);

        void On(string eventName, WsMessageDelegate handler);

        public void OffAllByEventName(string eventName);
        public void Off(WsMessageDelegate handler);
        public void Off(string action, WsMessageDelegate handler);

        Task WaitBeforeAsync(string  eventName);
        Task WaitBeforeAsync(string eventName, CancellationToken ct);
    }
}
