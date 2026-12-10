using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.NavigationMesh.Data
{
    public readonly record struct NavMeshBoundaryEdge(int TriangleIndex, int EdgeIndex, Vector3 Start, Vector3 End);
}
