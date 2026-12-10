using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.Core.Tiles.Meta
{
    public readonly struct NavTileBoundaryEdge
    {
        public readonly int TriangleIndex;
        public readonly byte EdgeIndex;

        public readonly NavTileDirection Direction;

        public readonly Vector3 Start;
        public readonly Vector3 End;

        public NavTileBoundaryEdge(int triangleIndex, byte edgeIndex, NavTileDirection direction, Vector3 start, Vector3 end)
        {
            TriangleIndex = triangleIndex;
            EdgeIndex = edgeIndex;
            Direction = direction;
            Start = start;
            End = end;
        }
    }
}
