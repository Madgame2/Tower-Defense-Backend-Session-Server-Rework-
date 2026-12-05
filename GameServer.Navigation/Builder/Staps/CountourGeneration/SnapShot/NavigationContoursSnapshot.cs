using GameServer.Navigation.Builder.Staps.CountourGeneration.Approximation.Models;
using GameServer.Navigation.Builder.Staps.CountourGeneration.Tracer.Models;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.Builder.Staps.CountourGeneration.SnapShot
{
    public readonly struct NavigationContourRegionRange
    {
        public int RegionId { get; }

        public int FirstContour { get; }

        public int ContourCount { get; }

        public NavigationContourRegionRange(
            int regionId,
            int firstContour,
            int contourCount)
        {
            RegionId = regionId;
            FirstContour = firstContour;
            ContourCount = contourCount;
        }
    }

    public readonly struct NavigationContourRange
    {
        public int FirstVertex { get; }

        public int VertexCount { get; }

        public int TypeCode { get; }

        public NavigationContourRange(
            int firstVertex,
            int vertexCount,
            int typeCode)
        {
            FirstVertex = firstVertex;
            VertexCount = vertexCount;
            TypeCode = typeCode;
        }
    }

    public readonly struct NavigationContourVertex
    {
        public Vector3 Position { get; }

        public int GridX { get; }

        public int GridZ { get; }

        public NavigationContourVertex(
            Vector3 position,
            int gridX,
            int gridZ)
        {
            Position = position;
            GridX = gridX;
            GridZ = gridZ;
        }
    }

    public readonly struct NavigationContourConnection
    {
        public int FaceA { get; }

        public int FaceB { get; }

        public ushort SharedClearance { get; }

        public int DirectionFromACode { get; }

        public NavigationContourConnection(
            int faceA,
            int faceB,
            ushort sharedClearance,
            int directionFromACode)
        {
            FaceA = faceA;
            FaceB = faceB;
            SharedClearance = sharedClearance;
            DirectionFromACode = directionFromACode;
        }
    }

    public class NavigationContoursSnapshot
    {
        public ReadOnlyMemory<NavigationContourRegionRange> Regions { get; }

        public ReadOnlyMemory<NavigationContourRange> Contours { get; }

        public ReadOnlyMemory<NavigationContourVertex> Vertices { get; }

        public ReadOnlyMemory<NavigationContourConnection> Connections { get; }

        public int RegionCount => Regions.Length;

        public int ContourCount => Contours.Length;

        public int VertexCount => Vertices.Length;

        public int ConnectionCount => Connections.Length;

        internal NavigationContoursSnapshot(
            NavigationContourRegionRange[] regions,
            NavigationContourRange[] contours,
            NavigationContourVertex[] vertices,
            NavigationContourConnection[] connections)
        {
            Regions = regions;
            Contours = contours;
            Vertices = vertices;
            Connections = connections;
        }
    }
}
