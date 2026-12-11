using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Tracer.Meta;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Approximation.Models
{
    internal struct ContourBoundaryContourRange
    {
        public int FirstVertex;
        public int VertexCount;

        public TracedContourType Type;
    }
}
