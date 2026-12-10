using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.NavigationMesh.Query.Models
{
    public readonly struct NavMeshQueryPoint
    {
        public int TriangleIndex { get; }
        public Vector3 Position { get; }

        public NavMeshQueryPoint(int triangleIndex, Vector3 position)
        {
            TriangleIndex = triangleIndex;
            Position = position;
        }
    }
}
