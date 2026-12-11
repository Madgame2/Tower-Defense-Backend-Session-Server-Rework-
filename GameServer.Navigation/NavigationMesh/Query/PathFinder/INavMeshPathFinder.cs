using GameServer.Navigation.NavigationMesh.Query.PathFinder.Model;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.NavigationMesh.Query.PathFinder
{
    public interface INavMeshPathFinder
    {
        bool TryCalculatePathCost(NavMesh navMesh, int startTriangleIndex, int goalTriangleIndex, Vector3 startPosition, Vector3 goalPosition, out float cost);

        bool TryFindPath(NavMesh navMesh, int startTriangleIndex, int goalTriangleIndex, Vector3 startPosition, Vector3 goalPosition, out INavMeshPathCorridor corridor);
    }
}
