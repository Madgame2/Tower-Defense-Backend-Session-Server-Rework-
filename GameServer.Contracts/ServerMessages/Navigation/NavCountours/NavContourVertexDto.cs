using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Contracts.ServerMessages.Navigation.NavCountours
{
    public struct NavContourVertexDto
    {
        public float X { get; set; }

        public float Y { get; set; }

        public float Z { get; set; }

        public int GridX { get; set; }

        public int GridZ { get; set; }
    }
}
