using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.NavigationMesh.Query.Exceptions
{
    public class PointNotBelongException: Exception
    {
        public PointNotBelongException(Vector3 point, NavMesh sourceNavMesh) : base($"point: {point} not belong to navMesh {sourceNavMesh}")
        {

        }
    }
}
