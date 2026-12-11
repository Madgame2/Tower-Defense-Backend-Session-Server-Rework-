using System;
using System.Buffers;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Tracer.Models
{
    internal sealed class TracedContoursMap : IDisposable
    {
        public TracedRegionRange[] Regions;
        public TracedContourRange[] Contours;
        public TracedContourVertex[] Vertices;
        public TracedContourEdge[] Edges;

        public int RegionCount;
        public int ContourCount;
        public int VertexCount;

        public void Dispose()
        {
            if (Regions != null)
            {
                ArrayPool<TracedRegionRange>.Shared.Return(Regions);
                Regions = null;
            }

            if (Contours != null)
            {
                ArrayPool<TracedContourRange>.Shared.Return(Contours);
                Contours = null;
            }

            if (Vertices != null)
            {
                ArrayPool<TracedContourVertex>.Shared.Return(Vertices);
                Vertices = null;
            }
        }
    }
}
