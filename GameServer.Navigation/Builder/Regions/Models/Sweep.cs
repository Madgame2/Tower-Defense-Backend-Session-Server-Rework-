using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.Regions.Models
{
    internal struct Sweep
    {
        public int NeighborRegionId;
        public int NeighborContactCount;

        public int RegionId;
    }
}
