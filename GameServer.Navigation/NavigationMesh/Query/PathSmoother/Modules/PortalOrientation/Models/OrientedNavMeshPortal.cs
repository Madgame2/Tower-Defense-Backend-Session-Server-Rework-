using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.NavigationMesh.Query.PathSmoother.Modules.PortalOrientation.Models
{
    internal readonly struct OrientedNavMeshPortal
    {
        public readonly Vector2 Left;
        public readonly Vector2 Right;

        public readonly Vector3 Left3D;
        public readonly Vector3 Right3D;

        public OrientedNavMeshPortal(Vector2 left, Vector2 right, Vector3 left3D, Vector3 right3D)
        {
            Left = left;
            Right = right;
            Left3D = left3D;
            Right3D = right3D;
        }
    }
}
