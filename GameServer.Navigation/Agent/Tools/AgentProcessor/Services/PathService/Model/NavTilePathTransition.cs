using GameServer.Navigation.Core.Tiles.Links.Meta;
using GameServer.Navigation.Core.Tiles.Links.Models;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.Agent.Tools.AgentProcessor.Services.PathService.Model
{
    public readonly record struct NavTilePathTransition(
        NavTileBoundaryKey BoundaryKey,
        int FromPortalIndex,
        int ToPortalIndex,
        NavTileBoundarySegment SharedSegment);
}
