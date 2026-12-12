using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.Agent.Tools.AgentProcessor.Services.PathService.Model
{
    public readonly record struct NavTileTraversalNode(
        Vector2 NavTileCoordinates,
        int EntryPortalIndex,
        int ExitPortalIndex)
    {
        public const int NoPortal = -1;
    }
}
