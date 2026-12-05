using GameServer.Contracts.interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Contracts.ServerMessages.Navigation.NavCountours
{
    public class NavContoursResponse : IServerResponce
    {
        public int ChunkX { get; set; }

        public int ChunkZ { get; set; }

        public NavContourRegionDto[] Regions { get; set; }
            = Array.Empty<NavContourRegionDto>();

        public NavContourDto[] Contours { get; set; }
            = Array.Empty<NavContourDto>();

        public NavContourVertexDto[] Vertices { get; set; }
            = Array.Empty<NavContourVertexDto>();

        public NavContourConnectionDto[] Connections { get; set; }
            = Array.Empty<NavContourConnectionDto>();
    }
}
