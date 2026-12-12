using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Agent.Tools.AgentProcessor.Services.PathService.Model
{
    public sealed record NavTilePath(
        NavTileTraversalNode[] Steps,
        NavTilePathTransition[] Transitions,
        float TotalCost);
}
