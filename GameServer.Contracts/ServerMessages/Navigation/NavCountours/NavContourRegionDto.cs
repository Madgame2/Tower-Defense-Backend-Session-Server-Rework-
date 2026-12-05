using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Contracts.ServerMessages.Navigation.NavCountours
{
    public struct NavContourRegionDto
    {
        public int RegionId { get; set; }

        public int FirstContour { get; set; }

        public int ContourCount { get; set; }
    }
}
