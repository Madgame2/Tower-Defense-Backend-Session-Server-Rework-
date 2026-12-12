using GameServer.Navigation.Agent.Tools.AgentProcessor.Services.PathService.Model;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.Agent.Tools.AgentProcessor.Services.PathService
{
    public interface INavTilePathService
    {
        Task<NavTilePath?> TryGetPathThroughNavTiles(Vector3 fromPoint, Vector3 destinationPoint);

    }
}
