using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Voxelization.Buffer.ValueObjects;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Voxelization.Models;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.Voxelization.Buffer
{
    internal struct RasterizationBuffer
    {
        public RasterizedSpan[] Items;
        public int Count;

        public void Initialize()
        {
            Items = ArrayPool<RasterizedSpan>.Shared.Rent(256);
            Count = 0;
        }

        public void Add(int columnIndex, HeightfieldSpan span)
        {
            EnsureCapacity();

            Items[Count++] = new RasterizedSpan
            {
                ColumnIndex = columnIndex,
                Span = span
            };
        }

        private void EnsureCapacity()
        {
            if (Count < Items.Length)
                return;

            RasterizedSpan[] newBuffer =
                ArrayPool<RasterizedSpan>.Shared.Rent(Items.Length * 2);

            Array.Copy(Items, newBuffer, Count);

            ArrayPool<RasterizedSpan>.Shared.Return(Items);

            Items = newBuffer;
        }

        public void Dispose()
        {
            if (Items != null)
            {
                ArrayPool<RasterizedSpan>.Shared.Return(Items);
                Items = null;
            }

            Count = 0;
        }
    }
}
