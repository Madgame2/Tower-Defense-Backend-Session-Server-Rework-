using GameServer.Navigation.NavMesh.Geometry;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.NavMesh
{
    internal struct NavMeshData
    {
        public NavMeshVertex[] Vertices;
        public int[] Indices;
        public NavMeshPolygon[] Poligons;
    }
}
