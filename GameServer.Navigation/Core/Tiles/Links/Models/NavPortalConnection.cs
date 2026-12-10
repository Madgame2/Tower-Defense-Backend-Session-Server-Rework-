using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.Core.Tiles.Links.Models
{
    public readonly record struct NavPortalConnection(
        int FirstTriangleIndex,
        int FirstEdgeIndex,
        int SecondTriangleIndex,
        int SecondEdgeIndex,
        Vector3 Start,
        Vector3 End
    );
}
