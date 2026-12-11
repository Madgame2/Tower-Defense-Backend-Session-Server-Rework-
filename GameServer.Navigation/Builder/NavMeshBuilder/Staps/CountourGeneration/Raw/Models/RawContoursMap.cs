using System;
using System.Buffers;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Raw.Models
{
    internal sealed class RawContoursMap : IDisposable
    {
        public RegionRawRange[] Regions;

        public RawContourVertex[] Vertices;
        public RawContourConnection[] Connections;

        public int RegionCount;

        public int VertexCount;
        public int ConnectionCount;

        public void Dispose()
        {
            if (Regions != null)
            {
                ArrayPool<RegionRawRange>.Shared.Return(Regions);
                Regions = null;
            }

            if (Vertices != null)
            {
                ArrayPool<RawContourVertex>.Shared.Return(Vertices);
                Vertices = null;
            }

            if (Connections != null)
            {
                ArrayPool<RawContourConnection>.Shared.Return(Connections);
                Connections = null;
            }
        }
    }
}
