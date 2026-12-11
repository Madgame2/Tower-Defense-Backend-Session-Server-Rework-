using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Connectivity.Meta;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.Connectivity.models
{
    internal struct CompactHeightfieldConnection
    {
        public int TargetSpanIndex;

        public ushort SharedClearance;

        public NavigationDirection Direction;

    }
}
