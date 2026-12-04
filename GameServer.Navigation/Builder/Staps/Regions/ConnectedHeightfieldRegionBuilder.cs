using GameServer.Navigation.Builder.Staps.Connectivity.models;
using GameServer.Navigation.Builder.Staps.Regions.Alghoritms.Base;
using GameServer.Navigation.Builder.Staps.Regions.Models;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.Staps.Regions
{
    internal class ConnectedHeightfieldRegionBuilder
    {
        private readonly IRegionPartitioner _partitioner;

        public ConnectedHeightfieldRegionBuilder(
            IRegionPartitioner partitioner)
        {
            _partitioner = partitioner
                ?? throw new ArgumentNullException(nameof(partitioner));
        }
        public RegionSet Build(ConnectedHeightfield source)
        {
            ArgumentNullException.ThrowIfNull(source);

            RegionSet result = new()
            {
                SpanCount = source.SpanCount,
                SpanRegionIds = ArrayPool<int>.Shared.Rent(source.SpanCount)
            };

            try
            {
                Array.Clear(
                    result.SpanRegionIds,
                    0,
                    source.SpanCount);

                result.RegionCount = _partitioner.Partition(
                    source,
                    result.SpanRegionIds);

                return result;
            }
            catch
            {
                result.Dispose();
                throw;
            }
        }
    }
}
