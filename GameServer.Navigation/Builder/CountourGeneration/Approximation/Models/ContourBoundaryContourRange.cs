using GameServer.Navigation.Builder.CountourGeneration.Tracer.Meta;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.CountourGeneration.Approximation.Models
{
    internal struct ContourBoundaryContourRange
    {
        public int FirstVertex;
        public int VertexCount;

        public TracedContourType Type;
    }
}
