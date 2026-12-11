using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Merge.Models
{
    internal struct RegionMergedRange
    {
        public int FirstVertex;
        public int VertexCount;

        public int FirstConnection;
        public int ConnectionCount;
    }
}
