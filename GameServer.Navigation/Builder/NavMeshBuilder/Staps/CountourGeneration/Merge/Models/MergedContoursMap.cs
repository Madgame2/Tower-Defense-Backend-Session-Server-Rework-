using System;
using System.Buffers;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Merge.Models
{
    internal sealed class MergedContoursMap : IDisposable
    {
        public RegionMergedRange[] Regions;

        public ContourVertex[] Vertices;
        public ContourConnection[] Connections;

        public int RegionCount;

        public int VertexCount;
        public int ConnectionCount;

        public void Dispose()
        {
            if (Regions != null)
            {
                ArrayPool<RegionMergedRange>.Shared.Return(Regions);
                Regions = null;
            }

            if (Vertices != null)
            {
                ArrayPool<ContourVertex>.Shared.Return(Vertices);
                Vertices = null;
            }

            if (Connections != null)
            {
                ArrayPool<ContourConnection>.Shared.Return(Connections);
                Connections = null;
            }
        }
    }
}
