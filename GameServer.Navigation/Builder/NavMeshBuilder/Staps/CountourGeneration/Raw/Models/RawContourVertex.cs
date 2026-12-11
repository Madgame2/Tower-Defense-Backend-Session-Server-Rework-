using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Raw.Models
{
    internal struct RawContourVertex
    {
        public Vector3 Position;

        // Координаты вершины в сетке Heightfield.
        public int GridX;
        public int GridZ;
    }
}
