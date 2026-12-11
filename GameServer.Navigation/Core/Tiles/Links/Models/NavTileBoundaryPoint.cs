using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Core.Tiles.Links.Models
{
    public readonly struct NavTileBoundaryPoint
    {
        public float Along { get; }

        public float Height { get; }

        public NavTileBoundaryPoint(float along, float height)
        {
            Along = along;
            Height = height;
        }
    }
}
