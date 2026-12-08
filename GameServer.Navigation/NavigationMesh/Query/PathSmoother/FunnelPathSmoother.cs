using GameServer.Navigation.NavigationMesh.Query.Models;
using GameServer.Navigation.NavigationMesh.Query.PathFinder.Model;
using GameServer.Navigation.NavigationMesh.Query.PathSmoother.Models;
using GameServer.Navigation.NavigationMesh.Query.PathSmoother.Modules;
using GameServer.Navigation.NavigationMesh.Query.PathSmoother.Modules.Funnel;
using GameServer.Navigation.NavigationMesh.Query.PathSmoother.Modules.Funnel.Models;
using GameServer.Navigation.NavigationMesh.Query.PathSmoother.Modules.PortalOrientation.Models;
using GameServer.Navigation.NavigationMesh.Query.PathSmoother.Modules.PortalOrientation.Unfolding;
using GameServer.Navigation.NavigationMesh.Query.PathSmoother.Modules.Unfolding;
using GameServer.Navigation.NavigationMesh.Query.PortalBuilder.Models;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using static GameServer.Navigation.NavigationMesh.Query.PathFinder.Model.NavMeshPathCorridor;

namespace GameServer.Navigation.NavigationMesh.Query.PathSmoother
{

    internal static class FunnelPathSmoother
    {

        public static NavMeshPath Smooth(NavMesh navMesh, NavMeshPathCorridor corridor, NavMeshPortalSequence portals)
        {
            ArgumentNullException.ThrowIfNull(navMesh);
            ArgumentNullException.ThrowIfNull(corridor);
            ArgumentNullException.ThrowIfNull(portals);

            Vector3 start = portals.Portals[0].EdgeStart;

            FunnelInputValidator.Validate(navMesh, corridor, portals,start);

            using UnfoldedNavMeshCorridor unfolded = NavMeshCorridorUnfolder.Unfold(navMesh, corridor, portals);

            Console.WriteLine($"GOAL PORTAL AFTER UNFOLD: {unfolded.Portals[^1].EdgeStart2D}");

            int portalCount = unfolded.PortalCount;

            OrientedNavMeshPortal[]? orientedPortals = null;
            FunnelCorner[]? funnelCorners = null;
            Vector3[]? pathCorners = null;

            try
            {
                orientedPortals = ArrayPool<OrientedNavMeshPortal>.Shared.Rent(portalCount);
                funnelCorners = ArrayPool<FunnelCorner>.Shared.Rent(portalCount);

                FunnelPortalOrienter.Build(corridor.Transitions, unfolded, portals.Portals, orientedPortals.AsSpan(0, portalCount));

                Console.WriteLine("========== ORIENTED PORTALS ==========");

                for (int i = 0; i < portalCount; i++)
                {
                    OrientedNavMeshPortal portal = orientedPortals[i];

                    Console.WriteLine($"PORTAL {i}");
                    Console.WriteLine($"Left:  {portal.Left} | 3D: {portal.Left3D}");
                    Console.WriteLine($"Right: {portal.Right} | 3D: {portal.Right3D}");
                }

                int cornerCount = FunnelAlgorithm.Build(orientedPortals.AsSpan(0, portalCount), funnelCorners.AsSpan(0, portalCount));

                pathCorners = ArrayPool<Vector3>.Shared.Rent(cornerCount);

                for (int i = 0; i < cornerCount; i++)
                    pathCorners[i] = funnelCorners[i].Position3D;

                NavMeshPath result = new NavMeshPath(pathCorners, cornerCount);
                pathCorners = null;

                return result;
            }
            finally
            {
                if (orientedPortals is not null)
                    ArrayPool<OrientedNavMeshPortal>.Shared.Return(orientedPortals);

                if (funnelCorners is not null)
                    ArrayPool<FunnelCorner>.Shared.Return(funnelCorners);

                if (pathCorners is not null)
                    ArrayPool<Vector3>.Shared.Return(pathCorners);
            }
        }
    }
}
