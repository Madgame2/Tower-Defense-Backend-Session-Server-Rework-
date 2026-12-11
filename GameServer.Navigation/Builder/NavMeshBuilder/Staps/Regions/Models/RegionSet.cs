using System;
using System.Buffers;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.Regions.Models
{
    internal sealed class RegionSet : IDisposable
    {
        public int[] SpanRegionIds;

        public int SpanCount;
        public int RegionCount;

        public void Dispose()
        {
            if (SpanRegionIds != null)
            {
                ArrayPool<int>.Shared.Return(SpanRegionIds);
                SpanRegionIds = null;
            }
        }
    }
}
