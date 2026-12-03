using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.Treangulate.Models
{
    internal struct NavMeshRegionRange
    {
        public int RegionId;
        public int FirstTriangle;
        public int TriangleCount;
    }
}
