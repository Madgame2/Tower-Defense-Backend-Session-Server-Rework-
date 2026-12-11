using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Raw.Models
{
    internal struct RegionRawRange
    {
        public int FirstVertex;
        public int VertexCount;

        public int FirstConnection;
        public int ConnectionCount;
    }
}
