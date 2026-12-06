using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.NavigationMesh.Query.PortalBuilder.Models
{
    internal readonly struct NavMeshPortal
    {
        public readonly Vector3 EdgeStart;
        public readonly Vector3 EdgeEnd;

        public NavMeshPortal(Vector3 edgeStart, Vector3 edgeEnd)
        {
            EdgeStart = edgeStart;
            EdgeEnd = edgeEnd;
        }
    }
}
