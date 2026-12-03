using GameServer.Navigation.Builder.CountourGeneration.Models.Meta;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.CountourGeneration.Raw.Models
{
    internal struct RawContourConnection
    {
        public int StartVertexIndex;
        public int EndVertexIndex;

        // Span, породивший это граничное ребро.
        public int SourceSpanIndex;

        // Сторона Span, на которой находится граница.
        public ContourSide Side;
    }
}
