using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Approximation.Models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Tracer.Models;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Models
{
    internal sealed class ContoursMap : IDisposable
    {
        public ContourBoundaryRegionRange[] Regions;
        public ContourBoundaryContourRange[] Contours;
        public TracedContourVertex[] Vertices;
        public ContourBoundaryConnection[] Connections;

        public int RegionCount;
        public int ContourCount;
        public int VertexCount;
        public int ConnectionCount;

        public void Dispose()
        {
            if (Regions != null)
            {
                if (Regions.Length > 0)
                    ArrayPool<ContourBoundaryRegionRange>.Shared.Return(Regions);

                Regions = null;
            }

            if (Contours != null)
            {
                if (Contours.Length > 0)
                    ArrayPool<ContourBoundaryContourRange>.Shared.Return(Contours);

                Contours = null;
            }

            if (Vertices != null)
            {
                if (Vertices.Length > 0)
                    ArrayPool<TracedContourVertex>.Shared.Return(Vertices);

                Vertices = null;
            }


            if (Connections != null)
            {
                if (Connections.Length > 0)
                    ArrayPool<ContourBoundaryConnection>.Shared.Return(Connections);

                Connections = null;
            }

            RegionCount = 0;
            ContourCount = 0;
            VertexCount = 0;
            ConnectionCount = 0;
        }

        /// <summary>
        /// Передаёт владение массивами из BoundaryMap
        /// в итоговую ContoursMap без копирования.
        /// </summary>
        internal static ContoursMap TakeOwnership(
            ContourBoundaryMap source)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            ContoursMap result = new()
            {
                Regions = source.Regions,
                Contours = source.Contours,
                Vertices = source.Vertices,
                Connections = source.Connections,

                ConnectionCount = source.ConnectionCount,
                RegionCount = source.RegionCount,
                ContourCount = source.ContourCount,
                VertexCount = source.VertexCount
            };

            // Источник больше не владеет массивами.
            source.Regions = null;
            source.Contours = null;
            source.Vertices = null;
            source.Connections = null;

            source.RegionCount = 0;
            source.ContourCount = 0;
            source.VertexCount = 0;
            source.ConnectionCount = 0;

            return result;
        }
    }
}
