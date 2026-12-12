using GameServer.Navigation.Agent.Tools.AgentProcessor.Services.PathService.Model;
using GameServer.Navigation.Core.Tiles;
using GameServer.Navigation.Core.Tiles.Links.Meta;
using GameServer.Navigation.Core.Tiles.Links.Models;
using GameServer.Navigation.Core.Tiles.Meta;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using static GameServer.Navigation.Agent.Tools.AgentProcessor.NavigatioAgentProcessor;

namespace GameServer.Domain.Services.Navigation
{
    public interface INavigationWorldPortalGraph
    {
        NavTileExternalNeighbor? GetExternalNeighbors(NavigationTile sourceTile, int sourcePortalIndex);
        Task<NavTileExternalNeighbor?> GetExternalNeighborsAsync(NavigationTile sourceTile, int sourcePortalIndex);
        Vector3 GetTransitionPoint(NavTileBoundaryKey boundaryKey, NavTileBoundarySegment sharedSegment);
    }

    public readonly record struct NavTileExternalNeighbor(
        Vector2 NavTileCoordinates,
        int EntryPortalIndex,
        NavTileBoundaryKey BoundaryKey,
        NavTileBoundarySegment SharedSegment);
}
