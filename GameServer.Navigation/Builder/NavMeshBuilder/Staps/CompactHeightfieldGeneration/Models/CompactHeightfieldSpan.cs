using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.CompactHeightfieldGeneration.Models
{
    internal struct CompactHeightfieldSpan
    {
        // Высота потенциальной опорной поверхности.
        public ushort FloorHeight;

        // Высота свободного пространства над поверхностью.
        public ushort Clearance;

        public Vector3 SurfaceNormal;

        // Тип поверхности.
        public byte AreaId;
    }
}
