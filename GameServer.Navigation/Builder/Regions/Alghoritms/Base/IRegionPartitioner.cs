using GameServer.Navigation.Builder.Connectivity.models;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.Regions.Alghoritms.Base
{
    internal interface IRegionPartitioner
    {
        int Partition(
            ConnectedHeightfield source,
            int[] spanRegionIds);
    }
}
