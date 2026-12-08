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


        Span<Vector3> ReferencePointsArray { get; }
        int ReferencePointsCount { get; set; }
        bool IsPathRebuildRequired { get; set;}


        int ReferencePointIndex { get; set; }
        float WaypointReachDistance { get; set; }
        Vector3 DesiredDirection { get; set; }

        void ExpandArray();
    }
}
