using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Agent.Tools.AgentProcessor.Models
{
    public sealed class NavigationPath
    {
        public NavTileLocalPath[] Segments { get; }

        public float TotalCost { get; }

        public NavigationPath(NavTileLocalPath[] segments, float totalCost)
        {
            Segments = segments;
            TotalCost = totalCost;
        }
    }
}
