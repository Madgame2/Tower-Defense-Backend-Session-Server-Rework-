using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Tracer.Models;
using GameServer.Navigation.NavigationMesh.Data;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.Treangulate.Models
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

        public NavMeshData DetachData()
        {
            var data = new NavMeshData(
                Vertices,
                Triangles,
                Regions,
                Connections,
                VertexCount,
                TriangleCount,
                RegionCount,
                ConnectionCount);

            // Передаём владение массивами.
            Vertices = null;
            Triangles = null;
            Regions = null;
            Connections = null;

            VertexCount = 0;
            TriangleCount = 0;
            RegionCount = 0;
            ConnectionCount = 0;

            return data;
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
