using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Tracer.Models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Treangulate.Models;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.NavigationMesh.Data
{
    public class NavMeshData : IDisposable
    {
        public TracedContourVertex[] Vertices { get; private set; }
        public NavMeshTriangle[] Triangles { get; private set; }
        public NavMeshRegionRange[] Regions { get; private set; }
        public NavMeshTriangleConnection[] Connections { get; private set; }

        public int VertexCount { get; private set; }
        public int TriangleCount { get; private set; }
        public int RegionCount { get; private set; }
        public int ConnectionCount { get; private set; }

        public NavMeshData(
            TracedContourVertex[] vertices,
            NavMeshTriangle[] triangles,
            NavMeshRegionRange[] regions,
            NavMeshTriangleConnection[] connections,
            int vertexCount,
            int triangleCount,
            int regionCount,
            int connectionCount)
        {
            Vertices = vertices;
            Triangles = triangles;
            Regions = regions;
            Connections = connections;

            VertexCount = vertexCount;
            TriangleCount = triangleCount;
            RegionCount = regionCount;
            ConnectionCount = connectionCount;
        }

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
