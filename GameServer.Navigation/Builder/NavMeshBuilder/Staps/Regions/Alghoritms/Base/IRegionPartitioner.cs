using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Connectivity.models;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.Regions.Alghoritms.Base
{
    internal interface IRegionPartitioner
    {
        int Partition(
            ConnectedHeightfield source,
            int[] spanRegionIds);
    }
}
