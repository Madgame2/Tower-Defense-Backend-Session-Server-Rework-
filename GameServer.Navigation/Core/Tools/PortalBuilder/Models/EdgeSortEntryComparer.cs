using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Core.Tools.PortalBuilder.Models
{
    internal class EdgeSortEntryComparer : IComparer<EdgeSortEntry>
    {
        public int Compare(EdgeSortEntry x, EdgeSortEntry y)
        {
            int componentComparison = x.ComponentRoot.CompareTo(y.ComponentRoot);

            if (componentComparison != 0)
                return componentComparison;

            int coordinateComparison = x.AlongCoordinate.CompareTo(y.AlongCoordinate);

            if (coordinateComparison != 0)
                return coordinateComparison;

            int heightComparison = x.Height.CompareTo(y.Height);

            if (heightComparison != 0)
                return heightComparison;

            return x.OriginalEdgeIndex.CompareTo(y.OriginalEdgeIndex);
        }
    }
}
