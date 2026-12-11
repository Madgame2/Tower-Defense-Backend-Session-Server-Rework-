using GameServer.Contracts.ServerMessages.Navigation.NavCountours;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.SnapShot;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Application.Session.Navigation.Convertors
{
    public static class NavigationContoursDebugMapper
    {
        public static NavContoursResponse CreateResponse(
            NavigationContoursSnapshot source,
            int chunkX,
            int chunkZ)
        {
            ArgumentNullException.ThrowIfNull(source);

            return new NavContoursResponse
            {
                ChunkX = chunkX,
                ChunkZ = chunkZ,

                Regions = MapRegions(source.Regions),
                Contours = MapContours(source.Contours),
                Vertices = MapVertices(source.Vertices),
                Connections = MapConnections(source.Connections)
            };
        }

        private static NavContourRegionDto[] MapRegions(
            ReadOnlyMemory<NavigationContourRegionRange> source)
        {
            var result = new NavContourRegionDto[source.Length];
            var span = source.Span;

            for (int i = 0; i < span.Length; i++)
            {
                ref readonly var item = ref span[i];

                result[i] = new NavContourRegionDto
                {
                    RegionId = item.RegionId,
                    FirstContour = item.FirstContour,
                    ContourCount = item.ContourCount
                };
            }

            return result;
        }

        private static NavContourDto[] MapContours(
            ReadOnlyMemory<NavigationContourRange> source)
        {
            var result = new NavContourDto[source.Length];
            var span = source.Span;

            for (int i = 0; i < span.Length; i++)
            {
                ref readonly var item = ref span[i];

                result[i] = new NavContourDto
                {
                    FirstVertex = item.FirstVertex,
                    VertexCount = item.VertexCount,
                    TypeCode = item.TypeCode
                };
            }

            return result;
        }

        private static NavContourVertexDto[] MapVertices(
            ReadOnlyMemory<NavigationContourVertex> source)
        {
            var result = new NavContourVertexDto[source.Length];
            var span = source.Span;

            for (int i = 0; i < span.Length; i++)
            {
                ref readonly var item = ref span[i];

                result[i] = new NavContourVertexDto
                {
                    X = item.Position.X,
                    Y = item.Position.Y,
                    Z = item.Position.Z,

                    GridX = item.GridX,
                    GridZ = item.GridZ
                };
            }

            return result;
        }

        private static NavContourConnectionDto[] MapConnections(
            ReadOnlyMemory<NavigationContourConnection> source)
        {
            var result = new NavContourConnectionDto[source.Length];
            var span = source.Span;

            for (int i = 0; i < span.Length; i++)
            {
                ref readonly var item = ref span[i];

                result[i] = new NavContourConnectionDto
                {
                    FaceA = item.FaceA,
                    FaceB = item.FaceB,
                    SharedClearance = item.SharedClearance,
                    DirectionFromACode = item.DirectionFromACode
                };
            }

            return result;
        }
    }
}
