using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.SnapShot
{
    internal static class NavigationContoursSnapshotFactory
    {
        public static NavigationContoursSnapshot Create(
            ContoursMap source)
        {
            ArgumentNullException.ThrowIfNull(source);

            ValidateSource(source.Regions, source.RegionCount, nameof(source.Regions));
            ValidateSource(source.Contours, source.ContourCount, nameof(source.Contours));
            ValidateSource(source.Vertices, source.VertexCount, nameof(source.Vertices));
            ValidateSource(source.Connections, source.ConnectionCount, nameof(source.Connections));

            var regions = new NavigationContourRegionRange[source.RegionCount];

            for (int i = 0; i < source.RegionCount; i++)
            {
                ref var item = ref source.Regions[i];

                regions[i] = new NavigationContourRegionRange(
                    item.RegionId,
                    item.FirstContour,
                    item.ContourCount);
            }

            var contours = new NavigationContourRange[source.ContourCount];

            for (int i = 0; i < source.ContourCount; i++)
            {
                ref var item = ref source.Contours[i];

                contours[i] = new NavigationContourRange(
                    item.FirstVertex,
                    item.VertexCount,
                    (int)item.Type);
            }

            var vertices = new NavigationContourVertex[source.VertexCount];

            for (int i = 0; i < source.VertexCount; i++)
            {
                ref var item = ref source.Vertices[i];

                vertices[i] = new NavigationContourVertex(
                    item.Position,
                    item.GridX,
                    item.GridZ);
            }

            var connections = new NavigationContourConnection[source.ConnectionCount];

            for (int i = 0; i < source.ConnectionCount; i++)
            {
                ref var item = ref source.Connections[i];

                connections[i] = new NavigationContourConnection(
                    item.FaceA,
                    item.FaceB,
                    item.SharedClearance,
                    (int)item.DirectionFromA);
            }

            return new NavigationContoursSnapshot(
                regions,
                contours,
                vertices,
                connections);
        }

        private static void ValidateSource<T>(
            T[] source,
            int count,
            string sourceName)
        {
            if (count < 0)
            {
                throw new InvalidOperationException(
                    $"{sourceName}: Count cannot be negative. Actual: {count}.");
            }

            if (count == 0)
                return;

            if (source == null)
            {
                throw new InvalidOperationException(
                    $"{sourceName}: Source array is null, but count is {count}.");
            }

            if (count > source.Length)
            {
                throw new InvalidOperationException(
                    $"{sourceName}: Count ({count}) exceeds array length ({source.Length}).");
            }
        }
    }
}
