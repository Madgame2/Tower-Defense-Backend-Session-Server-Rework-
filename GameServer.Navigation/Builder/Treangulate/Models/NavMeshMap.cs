using GameServer.Navigation.Builder.CountourGeneration.Tracer.Models;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.Treangulate.Models
{
    internal sealed class NavMeshMap : IDisposable
    {
        public TracedContourVertex[] Vertices;
        public NavMeshTriangle[] Triangles;
        public NavMeshRegionRange[] Regions;
        public NavMeshTriangleConnection[] Connections;

        public int VertexCount;
        public int TriangleCount;
        public int RegionCount;
        public int ConnectionCount;

        public void Dispose()
        {
            Return(Vertices);
            Return(Triangles);
            Return(Regions);
            Return(Connections);

            Vertices = null;
            Triangles = null;
            Regions = null;
            Connections = null;

            VertexCount = 0;
            TriangleCount = 0;
            RegionCount = 0;
            ConnectionCount = 0;
        }

        private static void Return<T>(T[] array)
        {
            if (array != null && array.Length > 0)
                ArrayPool<T>.Shared.Return(array);
        }
    }
}
