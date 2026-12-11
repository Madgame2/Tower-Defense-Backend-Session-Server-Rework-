using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.Connectivity.models
{
    internal struct ConnectedHeightfieldSpan
    {
        public ushort FloorHeight;
        public ushort Clearance;

        public Vector3 SurfaceNormal;

        public byte AreaId;
    }
}
