using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.Treangulate.Models
{
    public struct NavMeshTriangleConnection
    {
        public int TriangleA;
        public byte EdgeA;

        public int TriangleB;
        public byte EdgeB;
    }
}
