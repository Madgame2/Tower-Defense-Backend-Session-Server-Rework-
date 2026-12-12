using GameServer.Navigation.Agent.Tools.AgentProcessor.Models;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.Agent.Tools.AgentProcessor.Context
{
    public interface IAgentProcessorContext
    {
        Vector3 CurrentPosition { get; }
        Vector3 DestinationPoint { get; set; }

        bool IsPathRebuildRequired { get; set;}


        int ReferencePointIndex { get; set; }
        float WaypointReachDistance { get; set; }
        Vector3 DesiredDirection { get; set; }
        NavigationPath? NavigationPath { get; set; }
        int CurrentNavTilePathIndex { get; set; }
    }
}
