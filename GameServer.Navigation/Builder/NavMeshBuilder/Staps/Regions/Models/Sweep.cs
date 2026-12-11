using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.Regions.Models
{
    internal struct Sweep
    {
        public int NeighborRegionId;
        public int NeighborContactCount;

        public int RegionId;
    }
}
