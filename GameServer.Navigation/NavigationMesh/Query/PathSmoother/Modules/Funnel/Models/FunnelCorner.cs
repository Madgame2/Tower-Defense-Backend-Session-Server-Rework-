using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.NavigationMesh.Query.PathSmoother.Modules.Funnel.Models
{
    internal readonly struct FunnelCorner
    {
        public readonly Vector2 Position2D;
        public readonly Vector3 Position3D;
        public readonly int PortalIndex;

        public FunnelCorner(Vector2 position2D, Vector3 position3D, int portalIndex)
        {
            Position2D = position2D;
            Position3D = position3D;
            PortalIndex = portalIndex;
        }
    }
}
