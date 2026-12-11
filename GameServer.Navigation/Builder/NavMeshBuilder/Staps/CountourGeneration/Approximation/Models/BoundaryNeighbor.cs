using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Connectivity.Meta;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Approximation.Models
{
    internal struct BoundaryNeighbor
    {
        public int TargetSpanIndex;
        public int RegionId;

        public ushort SharedClearance;

        public NavigationDirection Direction;
    }
}
