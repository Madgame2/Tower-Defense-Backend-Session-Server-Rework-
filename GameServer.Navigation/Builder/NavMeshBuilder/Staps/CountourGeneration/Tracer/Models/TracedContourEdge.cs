using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Models.Meta;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Tracer.Models
{
    internal struct TracedContourEdge
    {
        public int SourceSpanIndex;
        public ContourSide Side;
    }
}
