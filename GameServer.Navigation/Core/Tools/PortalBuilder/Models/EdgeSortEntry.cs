using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Core.Tools.PortalBuilder.Models
{
    public readonly struct EdgeSortEntry
    {
        public int ComponentRoot { get; }
        public int OriginalEdgeIndex { get; }
        public float AlongCoordinate { get; }
        public float Height { get; }

        public EdgeSortEntry(int componentRoot, int originalEdgeIndex, float alongCoordinate, float height)
        {
            ComponentRoot = componentRoot;
            OriginalEdgeIndex = originalEdgeIndex;
            AlongCoordinate = alongCoordinate;
            Height = height;
        }
    }
}
