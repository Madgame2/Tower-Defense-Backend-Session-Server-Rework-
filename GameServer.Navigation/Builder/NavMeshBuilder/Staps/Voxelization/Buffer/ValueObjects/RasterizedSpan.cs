using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Voxelization.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.Voxelization.Buffer.ValueObjects
{
    internal struct RasterizedSpan : IComparable<RasterizedSpan>
    {
        public int ColumnIndex;
        public HeightfieldSpan Span;

        public int CompareTo(RasterizedSpan other)
        {
            int result = ColumnIndex.CompareTo(other.ColumnIndex);

            if (result != 0)
                return result;

            result = Span.Min.CompareTo(other.Span.Min);

            if (result != 0)
                return result;

            return Span.Max.CompareTo(other.Span.Max);
        }
    }
}
