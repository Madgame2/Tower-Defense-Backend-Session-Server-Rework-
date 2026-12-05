using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Contracts.ServerMessages.Navigation.NavCountours
{
    public struct NavContourDto
    {
        public int FirstVertex { get; set; }

        public int VertexCount { get; set; }

        public int TypeCode { get; set; }
    }
}
