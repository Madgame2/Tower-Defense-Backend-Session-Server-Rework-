using GameServer.Contracts.interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Contracts.WsMessaging.Base
{
    public struct WsResponce : IServerResponce
    {
        public Guid RequestId { get; set; }
        public int Code { get; set; }
        public bool Secsess { get; set; }
        public string Message { get; set; }
        public object Data { get; set; }
    }
}
