using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Approximation.Models
{
    internal struct ContourBoundaryRegionRange
    {
        public int RegionId;

        public int FirstContour;
        public int ContourCount;
    }
}
