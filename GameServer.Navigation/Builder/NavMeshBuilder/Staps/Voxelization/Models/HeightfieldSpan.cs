using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.Voxelization.Models
{
    internal struct HeightfieldSpan
    {
        public ushort Min;
        public ushort Max;

        public Vector3 SurfaceNormal;

        public byte AreaId;
    }
}
