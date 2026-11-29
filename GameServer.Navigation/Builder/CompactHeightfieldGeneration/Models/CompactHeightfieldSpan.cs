using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.CompactHeightfieldGeneration.Models
{
    internal struct CompactHeightfieldSpan
    {
        // Высота потенциальной опорной поверхности.
        public ushort FloorHeight;

        // Высота свободного пространства над поверхностью.
        public ushort Clearance;

        // Тип поверхности.
        public byte AreaId;
    }
}
