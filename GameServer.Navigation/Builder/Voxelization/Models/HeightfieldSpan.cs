using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.Voxelization.Models
{
    internal struct HeightfieldSpan
    {
        public ushort Min;
        public ushort Max;

        public byte AreaId;
    }
}
