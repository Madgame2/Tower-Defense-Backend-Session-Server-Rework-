using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Core.Tools.PortalBuilder.Models
{
    internal class BoundaryEndpointComparer : IComparer<BoundaryEndpoint>
    {
        public int Compare(BoundaryEndpoint x, BoundaryEndpoint y)
        {
            int directionComparison = x.Direction.CompareTo(y.Direction);

            if (directionComparison != 0)
                return directionComparison;

            int coordinateComparison = x.AlongCoordinate.CompareTo(y.AlongCoordinate);

            if (coordinateComparison != 0)
                return coordinateComparison;

            int heightComparison = x.Position.Y.CompareTo(y.Position.Y);

            if (heightComparison != 0)
                return heightComparison;

            int xComparison = x.Position.X.CompareTo(y.Position.X);

            if (xComparison != 0)
                return xComparison;

            return x.Position.Z.CompareTo(y.Position.Z);
        }
    }
}
