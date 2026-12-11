using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Tracer.Meta;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Tracer.Models
{
    internal struct TracedContourRange
    {
        public int FirstVertex;
        public int VertexCount;

        public TracedContourType Type;
    }
}
