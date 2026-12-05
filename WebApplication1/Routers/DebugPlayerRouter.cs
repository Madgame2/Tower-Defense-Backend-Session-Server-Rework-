using GameServer.Application.RpcControllers;
using GameServer.RpcControllers.DebugControllers;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Application.Routers
{
    internal class DebugPlayerRouter : DefaultPlayerRouter
    {
        public DebugNavMeshController _navMeshController;

        public DebugPlayerRouter(DebugNavMeshController navMeshController,InitConnectionController initController) : base(initController)
        {
            _navMeshController = navMeshController;
        }

        public override void DescribeRoutes(RouterDescriber describer)
        {
            base.DescribeRoutes(describer);

            describer.CreateRoute("Debug/GetNavMesh", _navMeshController.GetNavMesh);
            describer.CreateRoute("Debug/GetNavAres", _navMeshController.GetNavAreas);
        }
    }
}
