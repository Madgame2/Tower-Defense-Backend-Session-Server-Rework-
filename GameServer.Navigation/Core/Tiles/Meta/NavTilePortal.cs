using GameServer.Navigation.NavigationMesh.Query.Models;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.Core.Tiles.Meta
{
    public readonly struct NavTilePortal
    {
        public Vector3 Start { get; }
        public Vector3 End { get; }

        public int FirstBoundaryEdgeIndex { get; }
        public int BoundaryEdgeCount { get; }

        public NavTileDirection Direction { get; }
        public NavMeshQueryPoint QueryPoint { get; }

        public NavTilePortal(NavTileDirection direction, Vector3 start, Vector3 end, int firstBoundaryEdgeIndex, int boundaryEdgeCount, NavMeshQueryPoint queryPoint)
        {
            Direction = direction;
            Start = start;
            End = end;
            FirstBoundaryEdgeIndex = firstBoundaryEdgeIndex;
            BoundaryEdgeCount = boundaryEdgeCount;
            QueryPoint = queryPoint;
        }
    }
}
