using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.Core.Tiles.Links.Models
{
    public readonly struct NavPortalConnection
    {
        public int FirstPortalIndex { get; }

        public int SecondPortalIndex { get; }

        public NavTileBoundarySegment SharedSegment { get; }

        public NavPortalConnection(
            int firstPortalIndex,
            int secondPortalIndex,
            NavTileBoundarySegment sharedSegment)
        {
            FirstPortalIndex = firstPortalIndex;
            SecondPortalIndex = secondPortalIndex;
            SharedSegment = sharedSegment;
        }
    }
}
