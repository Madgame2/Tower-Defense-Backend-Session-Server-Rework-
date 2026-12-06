using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.NavigationMesh.Query.PathSmoother.Models
{
    internal readonly struct UnfoldedNavMeshPortal
    {
        public readonly Vector2 EdgeStart2D;
        public readonly Vector2 EdgeEnd2D;

        public readonly Vector3 EdgeStart3D;
        public readonly Vector3 EdgeEnd3D;

        public UnfoldedNavMeshPortal(
            Vector2 edgeStart2D,
            Vector2 edgeEnd2D,
            Vector3 edgeStart3D,
            Vector3 edgeEnd3D)
        {
            EdgeStart2D = edgeStart2D;
            EdgeEnd2D = edgeEnd2D;

            EdgeStart3D = edgeStart3D;
            EdgeEnd3D = edgeEnd3D;
        }
    }
}
