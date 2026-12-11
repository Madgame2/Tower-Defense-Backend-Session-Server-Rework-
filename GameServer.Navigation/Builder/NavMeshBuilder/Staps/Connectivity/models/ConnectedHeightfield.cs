using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CompactHeightfieldGeneration.Models;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.Connectivity.models
{
    internal sealed class ConnectedHeightfield : IDisposable
    {
        public CompactHeightfieldColumn[] Columns;
        public ConnectedHeightfieldSpan[] Spans;

        public int[] ConnectionOffsets;
        public CompactHeightfieldConnection[] Connections;

        public int Width;
        public int Depth;

        public int SpanCount;
        public int ConnectionCount;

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

            if (Spans != null && Spans.Length > 0)
            {
                ArrayPool<ConnectedHeightfieldSpan>.Shared.Return(Spans);
                Spans = null;
            }

            if (ConnectionOffsets != null)
            {
                ArrayPool<int>.Shared.Return(ConnectionOffsets);
                ConnectionOffsets = null;
            }

            if (Connections != null && Connections.Length > 0)
            {
                ArrayPool<CompactHeightfieldConnection>.Shared.Return(Connections);
                Connections = null;
            }

            Width = 0;
            Depth = 0;
            SpanCount = 0;
            ConnectionCount = 0;
        }
    }
}
