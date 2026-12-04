using GameServer.Application.Messaging;
using GameServer.Application.Routers.Base;
using GameServer.Application.RpcControllers;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Application.Routers
{
    internal class DefaultPlayerRouter : ClientRouterDescriptionBase
    {
        private readonly InitConnectionController _initController;

        public DefaultPlayerRouter(InitConnectionController initController)
        {
            _initController = initController;
        }

        public override void DescribeRoutes(RouterDescriber describer)
        {
            describer.CreateRoute("ClientReady", _initController.SetClinetReady);
        }

    }
}
