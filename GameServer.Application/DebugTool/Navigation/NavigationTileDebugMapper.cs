using GameServer.Contracts.ServerMessages;
using GameServer.Contracts.ServerMessages.Navigation.NavTile;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Treangulate.Models;
using GameServer.Navigation.Core.Tiles;
using GameServer.Navigation.NavigationMesh;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Application.DebugTool.Navigation
{
    public static class NavigationTileDebugMapper
    {
        public static NavTilePayload CreateResponse(NavigationTile tile)
        {
            ArgumentNullException.ThrowIfNull(tile);

            NavMesh navMesh = tile.NavMesh;

            NavTilePayload response = new()
            {
                CoordinateX = tile.Coordinates.X,
                CoordinateZ = tile.Coordinates.Z,
                TileState = (int)tile.TileState,

                Vertices = Array.Empty<NavTileVertex>(),
                Triangles = Array.Empty<NavTileTriangle>(),
                Regions = Array.Empty<NavTileRegion>(),
                Connections = Array.Empty<NavTileConnection>()
            };

            if (navMesh == null || navMesh.IsDisposed)
                return response;

            response.Vertices = CreateVertices(navMesh);
            response.Triangles = CreateTriangles(navMesh);
            response.Regions = CreateRegions(navMesh);
            response.Connections = CreateConnections(navMesh);

            return response;
        }
        private static NavTileVertex[] CreateVertices(NavMesh navMesh)
        {
            NavTileVertex[] result =
                new NavTileVertex[navMesh.VertexCount];

            for (int i = 0; i < result.Length; i++)
            {
                Vector3 position = navMesh.GetVertexPosition(i);

                result[i] = new NavTileVertex
                {
                    X = position.X,
                    Y = position.Y,
                    Z = position.Z
                };
            }

            return result;
        }

        private static NavTileTriangle[] CreateTriangles(NavMesh navMesh)
        {
            NavTileTriangle[] result =
                new NavTileTriangle[navMesh.TriangleCount];

            for (int i = 0; i < result.Length; i++)
            {
                NavMeshTriangle triangle = navMesh.GetTriangle(i);

                result[i] = new NavTileTriangle
                {
                    A = triangle.A,
                    B = triangle.B,
                    C = triangle.C
                };
            }

            return result;
        }

        private static NavTileRegion[] CreateRegions(NavMesh navMesh)
        {
            NavTileRegion[] result =
                new NavTileRegion[navMesh.RegionCount];

            for (int i = 0; i < result.Length; i++)
            {
                NavMeshRegionRange region = navMesh.GetRegion(i);

                result[i] = new NavTileRegion
                {
                    RegionId = region.RegionId,
                    FirstTriangle = region.FirstTriangle,
                    TriangleCount = region.TriangleCount
                };
            }

            return result;
        }

        private static NavTileConnection[] CreateConnections(
            NavMesh navMesh)
        {
            NavTileConnection[] result =
                new NavTileConnection[navMesh.ConnectionCount];

            for (int i = 0; i < result.Length; i++)
            {
                NavMeshTriangleConnection connection =
                    navMesh.GetConnection(i);

                result[i] = new NavTileConnection
                {
                    TriangleA = connection.TriangleA,
                    EdgeA = connection.EdgeA,

                    TriangleB = connection.TriangleB,
                    EdgeB = connection.EdgeB
                };
            }

            return result;
        }
    }
}
