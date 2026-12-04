using GameServer.Application.Interfaces;
using GameServer.Application.Model;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Application.Routers.Base
{
    public abstract class ClientRouterDescriptionBase
    {
        private readonly Dictionary<string, WsMessageDelegate> _routMap = new();
        private RouterDescriber describer = new();

        internal void SubscribeToRoutes(ClientConnection clientConnection)
        {
            DescribeRoutes(describer);

            foreach (var entry in describer.GetRouts)
            {
                clientConnection.Router.On(entry.uri, entry.handler);
                _routMap.Add(entry.uri, entry.handler);
            }

            describer.Dispose();
        }

        public abstract void DescribeRoutes(RouterDescriber describer);

        public class RouterDescriber: IDisposable
        {
            private List<(string uri, WsMessageDelegate handler)> _routMap = new();

            public void CreateRoute(string uri, WsMessageDelegate handler)
            {
                _routMap.Add((uri, handler));
            }

            public void Dispose()
            {
                _routMap.Clear();
            }

            public IEnumerable<(string uri, WsMessageDelegate handler)> GetRouts => _routMap;
        }
    }
}
