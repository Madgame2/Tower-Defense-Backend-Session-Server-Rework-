using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Tracer.Models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Treangulate.Models;
using GameServer.Navigation.NavigationMesh;
using GameServer.Navigation.NavigationMesh.Data;
using GameServer.Navigation.NavigationMesh.Query.PathFinder.Model;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using static GameServer.Navigation.NavigationMesh.Query.PathFinder.Model.NavMeshPathCorridor;

namespace GameServer.Tests
{
    internal static class NavMeshTestFactory
    {
        public static Vector3[] Triangle(Vector3 a, Vector3 b, Vector3 c)
        {
            return new[] { a, b, c };
        }

        public static NavMeshTriangleConnection Link(int triangleA, byte edgeA, int triangleB, byte edgeB)
        {
            return new NavMeshTriangleConnection
            {
                TriangleA = triangleA,
                EdgeA = edgeA,
                TriangleB = triangleB,
                EdgeB = edgeB
            };
        }

        public static NavMeshTransition Transition(int triangleA, byte edgeA, int triangleB, byte edgeB)
        {
            return new NavMeshTransition
            {
                TriangleA = triangleA,
                EdgeA = edgeA,
                TriangleB = triangleB,
                EdgeB = edgeB
            };
        }

        public static NavMesh CreateNavMesh(Vector3[][] triangleVertices, params NavMeshTriangleConnection[] links)
        {
            ArgumentNullException.ThrowIfNull(triangleVertices);
            ArgumentNullException.ThrowIfNull(links);

            if (triangleVertices.Length == 0)
                throw new ArgumentException("At least one triangle is required.", nameof(triangleVertices));

            int triangleCount = triangleVertices.Length;
            int vertexCount = checked(triangleCount * 3);
            int connectionCount = links.Length;

            TracedContourVertex[]? vertices = null;
            NavMeshTriangle[]? triangles = null;
            NavMeshRegionRange[]? regions = null;
            NavMeshTriangleConnection[]? connections = null;

            try
            {
                vertices = ArrayPool<TracedContourVertex>.Shared.Rent(vertexCount);
                triangles = ArrayPool<NavMeshTriangle>.Shared.Rent(triangleCount);
                regions = ArrayPool<NavMeshRegionRange>.Shared.Rent(1);
                connections = ArrayPool<NavMeshTriangleConnection>.Shared.Rent(Math.Max(1, connectionCount));

                int vertexIndex = 0;

                for (int i = 0; i < triangleCount; i++)
                {
                    Vector3[] source = triangleVertices[i];

                    if (source is null || source.Length != 3)
                        throw new ArgumentException($"Triangle {i} must have exactly three vertices.", nameof(triangleVertices));

                    vertices[vertexIndex] = new TracedContourVertex
                    {
                        Position = source[0],
                        GridX = 0,
                        GridZ = 0
                    };

                    vertices[vertexIndex + 1] = new TracedContourVertex
                    {
                        Position = source[1],
                        GridX = 0,
                        GridZ = 0
                    };

                    vertices[vertexIndex + 2] = new TracedContourVertex
                    {
                        Position = source[2],
                        GridX = 0,
                        GridZ = 0
                    };

                    triangles[i] = new NavMeshTriangle
                    {
                        A = vertexIndex,
                        B = vertexIndex + 1,
                        C = vertexIndex + 2
                    };

                    vertexIndex += 3;
                }

                Array.Copy(links, connections, connectionCount);

                NavMeshData data = new NavMeshData(vertices, triangles, regions, connections, vertexCount, triangleCount, 0, connectionCount);

                vertices = null;
                triangles = null;
                regions = null;
                connections = null;

                try
                {
                    return new NavMesh(data);
                }
                catch
                {
                    data.Dispose();
                    throw;
                }
            }
            finally
            {
                if (vertices is not null)
                    ArrayPool<TracedContourVertex>.Shared.Return(vertices);

                if (triangles is not null)
                    ArrayPool<NavMeshTriangle>.Shared.Return(triangles);

                if (regions is not null)
                    ArrayPool<NavMeshRegionRange>.Shared.Return(regions);

                if (connections is not null)
                    ArrayPool<NavMeshTriangleConnection>.Shared.Return(connections);
            }
        }

        public static NavMeshPathCorridor CreateCorridor(int[] triangleIndices, params NavMeshTransition[] transitions)
        {
            ArgumentNullException.ThrowIfNull(triangleIndices);
            ArgumentNullException.ThrowIfNull(transitions);

            int[]? triangleBuffer = null;
            NavMeshTransition[]? transitionBuffer = null;

            try
            {
                triangleBuffer = ArrayPool<int>.Shared.Rent(Math.Max(1, triangleIndices.Length));
                transitionBuffer = ArrayPool<NavMeshTransition>.Shared.Rent(Math.Max(1, transitions.Length));

                Array.Copy(triangleIndices, triangleBuffer, triangleIndices.Length);
                Array.Copy(transitions, transitionBuffer, transitions.Length);

                NavMeshPathCorridor result = new NavMeshPathCorridor(triangleBuffer, triangleIndices.Length, transitionBuffer, transitions.Length);

                triangleBuffer = null;
                transitionBuffer = null;

                return result;
            }
            finally
            {
                if (triangleBuffer is not null)
                    ArrayPool<int>.Shared.Return(triangleBuffer);

                if (transitionBuffer is not null)
                    ArrayPool<NavMeshTransition>.Shared.Return(transitionBuffer);
            }
        }
    }
}
