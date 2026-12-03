using GameServer.Navigation.Builder.CountourGeneration.Tracer.Meta;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.CountourGeneration.Tracer.Models
{
    internal struct TracedContourRange
    {
        public int FirstVertex;
        public int VertexCount;

        public TracedContourType Type;
    }
}
