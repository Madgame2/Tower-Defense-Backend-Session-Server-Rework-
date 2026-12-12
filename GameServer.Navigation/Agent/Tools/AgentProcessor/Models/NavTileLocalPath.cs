using GameServer.Navigation.Agent.Tools.AgentProcessor.Services.PathService.Model;
using GameServer.Navigation.Core.Tiles;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.Agent.Tools.AgentProcessor.Models
{
    public sealed class NavTileLocalPath
    {
        public NavigationTile NavTile { get; }

        public NavTileTraversalNode Traversal { get; }

        public Vector3 EntryPoint { get; }

        public Vector3 ExitPoint { get; }

        public Vector3[] ReferencePoints { get; }

        public int ReferencePointsCount => ReferencePoints.Length;

        public NavTileLocalPath(NavigationTile navTile, NavTileTraversalNode traversal, Vector3 entryPoint, Vector3 exitPoint, Vector3[] referencePoints)
        {
            NavTile = navTile;
            Traversal = traversal;
            EntryPoint = entryPoint;
            ExitPoint = exitPoint;
            ReferencePoints = referencePoints;
        }
    }
}
