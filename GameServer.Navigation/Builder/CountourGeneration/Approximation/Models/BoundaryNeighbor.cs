using GameServer.Navigation.Builder.Connectivity.Meta;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.CountourGeneration.Approximation.Models
{
    internal struct BoundaryNeighbor
    {
        public int TargetSpanIndex;
        public int RegionId;

        public ushort SharedClearance;

        public NavigationDirection Direction;
    }
}
