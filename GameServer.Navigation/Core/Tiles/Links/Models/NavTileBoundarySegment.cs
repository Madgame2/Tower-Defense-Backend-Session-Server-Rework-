using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Core.Tiles.Links.Models
{
    public readonly struct NavTileBoundarySegment
    {
        public NavTileBoundaryPoint Start { get; }

        public NavTileBoundaryPoint End { get; }

        public NavTileBoundarySegment(
            NavTileBoundaryPoint start,
            NavTileBoundaryPoint end)
        {
            Start = start;
            End = end;
        }
    }
}
