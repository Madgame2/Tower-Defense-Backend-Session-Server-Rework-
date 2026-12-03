using GameServer.Navigation.Builder.CountourGeneration.Tracer.Meta;
using GameServer.Navigation.Builder.CountourGeneration.Tracer.Models;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.CountourGeneration.Approximation.Models
{
    internal sealed class ContourBoundaryMap : IDisposable
    {
        public ContourBoundaryRegionRange[] Regions;
        public ContourBoundaryContourRange[] Contours;
        public TracedContourVertex[] Vertices;

        public ContourBoundaryConnection[] Connections;

        public int RegionCount;
        public int ContourCount;
        public int VertexCount;
        public int ConnectionCount;

        public void Dispose()
        {
            if (Regions != null && Regions.Length > 0)
            {
                ArrayPool<ContourBoundaryRegionRange>.Shared.Return(Regions);
                Regions = null;
            }

            if (Contours != null && Contours.Length > 0)
            {
                ArrayPool<ContourBoundaryContourRange>.Shared.Return(Contours);
                Contours = null;
            }

            if (Vertices != null && Vertices.Length > 0)
            {
                ArrayPool<TracedContourVertex>.Shared.Return(Vertices);
                Vertices = null;
            }

            if (Connections != null && Connections.Length > 0)
            {
                ArrayPool<ContourBoundaryConnection>.Shared.Return(Connections);
                Connections = null;
            }
        }
    }
}
