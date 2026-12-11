using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Models.Meta;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Merge.Models
{
    internal struct ContourConnection
    {
        public int StartVertexIndex;
        public int EndVertexIndex;

        public int SourceSpanIndex;
        public ContourSide Side;
    }
}
