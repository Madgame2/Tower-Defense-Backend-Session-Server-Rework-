using System;
using System.Buffers;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.CompactHeightfieldGeneration.Models
{
    internal sealed class CompactHeightfield : IDisposable
    {
        public CompactHeightfieldColumn[] Columns;
        public CompactHeightfieldSpan[] Spans;

        public int Width;
        public int Depth;
        public int SpanCount;

        public float CellSize;
        public float CellHeight;

        public Vector3 Origin;

        public void Dispose()
        {
            if (Columns != null)
            {
                ArrayPool<CompactHeightfieldColumn>.Shared.Return(Columns);
                Columns = null;
            }

            if (Spans != null)
            {
                ArrayPool<CompactHeightfieldSpan>.Shared.Return(Spans);
                Spans = null;
            }

            Width = 0;
            Depth = 0;
            SpanCount = 0;
        }
    }
}
