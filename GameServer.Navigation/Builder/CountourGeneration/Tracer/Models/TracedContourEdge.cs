using GameServer.Navigation.Builder.CountourGeneration.Models.Meta;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.CountourGeneration.Tracer.Models
{
    internal struct TracedContourEdge
    {
        public int SourceSpanIndex;
        public ContourSide Side;
    }
}
