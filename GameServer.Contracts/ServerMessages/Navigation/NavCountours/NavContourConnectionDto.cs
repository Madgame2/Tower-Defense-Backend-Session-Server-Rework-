using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Contracts.ServerMessages.Navigation.NavCountours
{
    public struct NavContourConnectionDto
    {
        public int FaceA { get; set; }

        public int FaceB { get; set; }

        public ushort SharedClearance { get; set; }

        public int DirectionFromACode { get; set; }
    }
}
