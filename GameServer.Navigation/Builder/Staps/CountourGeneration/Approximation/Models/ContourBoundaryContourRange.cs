using GameServer.Navigation.Builder.Staps.CountourGeneration.Tracer.Meta;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.Staps.CountourGeneration.Approximation.Models
{
    internal struct ContourBoundaryContourRange
    {
        public int FirstVertex;
        public int VertexCount;

        public TracedContourType Type;
    }
}
