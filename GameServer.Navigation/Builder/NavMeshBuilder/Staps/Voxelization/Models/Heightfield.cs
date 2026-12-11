using System;
using System.Buffers;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.Voxelization.Models
{
    internal class Heightfield : IDisposable
    {
        public HeightfieldColumn[] Columns;
        public HeightfieldSpan[] Spans;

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
                ArrayPool<HeightfieldColumn>.Shared.Return(Columns);
                Columns = null;
            }

            if (Spans != null && Spans.Length > 0)
            {
                ArrayPool<HeightfieldSpan>.Shared.Return(Spans);
                Spans = null;
            }

            Width = 0;
            Depth = 0;
            SpanCount = 0;
        }
    }
}
