using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.NavMesh.Geometry
{
    public struct NavMeshPolygon
    {
        // Индексы вершин в NavMeshData.Vertices
        public int A;
        public int B;
        public int C;

        // ID соседних треугольников
        public int NeighborA;
        public int NeighborB;
        public int NeighborC;
    }
}
