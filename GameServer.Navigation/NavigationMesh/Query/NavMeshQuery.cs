using GameServer.Navigation.Builder.Staps.Treangulate.Models;
using GameServer.Navigation.NavigationMesh.Query.Exceptions;
using GameServer.Navigation.NavigationMesh.Query.Models;
using GameServer.Navigation.NavigationMesh.Query.PathFinder;
using GameServer.Navigation.NavigationMesh.Query.PathFinder.Model;
using GameServer.Navigation.NavigationMesh.Query.PathSmoother;
using GameServer.Navigation.NavigationMesh.Query.PathSmoother.Geometry;
using GameServer.Navigation.NavigationMesh.Query.PortalBuilder;
using GameServer.Navigation.NavigationMesh.Query.PortalBuilder.Models;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.NavigationMesh.Query
{
    public class NavMeshQuery
    {
        private const float BarycentricEpsilon = 1e-5f;

        private readonly NavMesh _navMesh;
        private readonly NavMeshPathfinder _pathFinder;

        public NavMeshQuery(NavMesh navMesh)
        {
            _navMesh = navMesh;
            _pathFinder = new(navMesh);
        }


        public bool TryGetPath(Vector3 from, Vector3 to, out NavMeshPath navPath)
        {
            navPath = null;

            if (!TryFindContainingTriangle(from, float.PositiveInfinity, out int fromIndex, out Vector3 surfaceStart))
                return false;

            if (!TryFindContainingTriangle(to, float.PositiveInfinity, out int toIndex, out Vector3 surfaceGoal))
                return false;

            if (!_pathFinder.TryFindPath(fromIndex, toIndex, out NavMeshPathCorridor corridor))
                return false;

            using var corridorOwner = corridor;

            using var portals = NavMeshPortalBuilder.Build(_navMesh, corridor, surfaceStart, surfaceGoal);

            navPath = FunnelPathSmoother.Smooth(_navMesh, corridor, portals);

            // Временная диагностика только для нашего тестового случая.
            if (fromIndex == 121 && toIndex == 137)
            {
                Console.WriteLine("========== RUNNING DIRECT CORRIDOR TEST ==========");
                Console.WriteLine($"Start: {surfaceStart}");
                Console.WriteLine($"Goal: {surfaceGoal}");

                DebugDirectCorridor(_navMesh, surfaceStart, surfaceGoal);
            }

            return true;
        }




        private static void DebugDirectCorridor(NavMesh navMesh, Vector3 start, Vector3 goal)
        {
            const int triangleCount = 8;
            const int transitionCount = 7;

            int[]? triangleBuffer = ArrayPool<int>.Shared.Rent(triangleCount);
            NavMeshPathCorridor.NavMeshTransition[]? transitionBuffer = ArrayPool<NavMeshPathCorridor.NavMeshTransition>.Shared.Rent(transitionCount);

            NavMeshPathCorridor? directCorridor = null;
            NavMeshPortalSequence? directPortals = null;

            try
            {
                triangleBuffer[0] = 121;
                triangleBuffer[1] = 122;
                triangleBuffer[2] = 123;
                triangleBuffer[3] = 133;
                triangleBuffer[4] = 134;
                triangleBuffer[5] = 135;
                triangleBuffer[6] = 136;
                triangleBuffer[7] = 137;

                transitionBuffer[0] = new NavMeshPathCorridor.NavMeshTransition(121, 2, 122, 1);
                transitionBuffer[1] = new NavMeshPathCorridor.NavMeshTransition(122, 2, 123, 1);
                transitionBuffer[2] = new NavMeshPathCorridor.NavMeshTransition(123, 2, 133, 1);
                transitionBuffer[3] = new NavMeshPathCorridor.NavMeshTransition(133, 2, 134, 1);
                transitionBuffer[4] = new NavMeshPathCorridor.NavMeshTransition(134, 2, 135, 1);
                transitionBuffer[5] = new NavMeshPathCorridor.NavMeshTransition(135, 2, 136, 0);
                transitionBuffer[6] = new NavMeshPathCorridor.NavMeshTransition(136, 2, 137, 0);

                directCorridor = new NavMeshPathCorridor(triangleBuffer, triangleCount, transitionBuffer, transitionCount);

                triangleBuffer = null;
                transitionBuffer = null;

                directPortals = NavMeshPortalBuilder.Build(navMesh, directCorridor, start, goal);

                NavMeshPath directPath = FunnelPathSmoother.Smooth(navMesh, directCorridor, directPortals);

                ReadOnlySpan<Vector3> corners = directPath.Corners;

                float lengthXZ = 0f;
                float length3D = 0f;

                Console.WriteLine("========== DIRECT CORRIDOR FUNNEL ==========");

                for (int i = 0; i < corners.Length; i++)
                {
                    Console.WriteLine($"Corner {i}: {corners[i]}");

                    if (i == 0)
                        continue;

                    Vector3 previous = corners[i - 1];
                    Vector3 current = corners[i];

                    float dx = current.X - previous.X;
                    float dz = current.Z - previous.Z;

                    lengthXZ += MathF.Sqrt(dx * dx + dz * dz);
                    length3D += Vector3.Distance(previous, current);
                }

                Console.WriteLine($"Direct Funnel Length XZ: {lengthXZ}");
                Console.WriteLine($"Direct Funnel Length 3D: {length3D}");

                // Освободи directPath тем же способом,
                // которым освобождается обычный результат FunnelPathSmoother.Smooth.
            }
            finally
            {
                directPortals?.Dispose();
                directCorridor?.Dispose();

                if (triangleBuffer is not null)
                    ArrayPool<int>.Shared.Return(triangleBuffer);

                if (transitionBuffer is not null)
                    ArrayPool<NavMeshPathCorridor.NavMeshTransition>.Shared.Return(transitionBuffer);
            }
        }

        public bool TryFindContainingTriangle(Vector3 position, out int triangleIndex)
        {
            return TryFindContainingTriangle(position, float.PositiveInfinity, out triangleIndex, out _);
        }

        public bool TryFindContainingTriangle(Vector3 position, float maxVerticalDistance, out int triangleIndex)
        {
            return TryFindContainingTriangle(position, maxVerticalDistance, out triangleIndex, out _);
        }

        public bool TryFindContainingTriangle(Vector3 position, float maxVerticalDistance, out int triangleIndex, out Vector3 surfacePosition)
        {
            triangleIndex = -1;
            surfacePosition = default;

            if (_navMesh.TriangleCount == 0)
                return false;

            if (maxVerticalDistance < 0f || float.IsNaN(maxVerticalDistance))
                throw new ArgumentOutOfRangeException(nameof(maxVerticalDistance));

            if (!float.IsFinite(position.X) || !float.IsFinite(position.Y) || !float.IsFinite(position.Z))
                return false;

            int bestTriangle = -1;
            Vector3 bestSurfacePosition = default;
            float bestVerticalDistance = float.PositiveInfinity;

            if (_navMesh.TriangleIndex == null)
            {
                for (int i = 0; i < _navMesh.TriangleCount; i++)
                {
                    if (!TryGetTriangleSurfacePosition(i, position, out Vector3 candidateSurface, out float verticalDistance))
                        continue;

                    if (verticalDistance > maxVerticalDistance || verticalDistance >= bestVerticalDistance)
                        continue;

                    bestVerticalDistance = verticalDistance;
                    bestTriangle = i;
                    bestSurfacePosition = candidateSurface;
                }
            }
            else
            {
                Vector2 positionXZ = new(position.X, position.Z);

                Span<int> candidates = stackalloc int[64];

                int candidateCount = _navMesh.TriangleIndex.QueryPointCandidates(positionXZ, candidates);

                if (candidateCount > candidates.Length)
                {
                    int[] rented = ArrayPool<int>.Shared.Rent(candidateCount);

                    try
                    {
                        int actualCount = _navMesh.TriangleIndex.QueryPointCandidates(positionXZ, rented.AsSpan(0, candidateCount));
                        int count = Math.Min(actualCount, candidateCount);

                        for (int i = 0; i < count; i++)
                        {
                            int candidateTriangle = rented[i];

                            if (!TryGetTriangleSurfacePosition(candidateTriangle, position, out Vector3 candidateSurface, out float verticalDistance))
                                continue;

                            if (verticalDistance > maxVerticalDistance || verticalDistance >= bestVerticalDistance)
                                continue;

                            bestVerticalDistance = verticalDistance;
                            bestTriangle = candidateTriangle;
                            bestSurfacePosition = candidateSurface;
                        }
                    }
                    finally
                    {
                        ArrayPool<int>.Shared.Return(rented);
                    }
                }
                else
                {
                    for (int i = 0; i < candidateCount; i++)
                    {
                        int candidateTriangle = candidates[i];

                        if (!TryGetTriangleSurfacePosition(candidateTriangle, position, out Vector3 candidateSurface, out float verticalDistance))
                            continue;

                        if (verticalDistance > maxVerticalDistance || verticalDistance >= bestVerticalDistance)
                            continue;

                        bestVerticalDistance = verticalDistance;
                        bestTriangle = candidateTriangle;
                        bestSurfacePosition = candidateSurface;
                    }
                }
            }

            if (bestTriangle < 0)
                return false;

            triangleIndex = bestTriangle;
            surfacePosition = bestSurfacePosition;

            return true;
        }

        private bool TryGetTriangleSurfacePosition(int triangleIndex, Vector3 position, out Vector3 surfacePosition, out float verticalDistance)
        {
            surfacePosition = default;
            verticalDistance = 0f;

            _navMesh.GetTriangleVertices(triangleIndex, out Vector3 a, out Vector3 b, out Vector3 c);

            Vector2 p = new(position.X, position.Z);

            Vector2 a2 = new(a.X, a.Z);
            Vector2 b2 = new(b.X, b.Z);
            Vector2 c2 = new(c.X, c.Z);

            Vector2 ab = b2 - a2;
            Vector2 ac = c2 - a2;
            Vector2 ap = p - a2;

            float denominator = Cross(ab, ac);

            if (MathF.Abs(denominator) <= 1e-8f)
                return false;

            float u = Cross(ap, ac) / denominator;
            float v = Cross(ab, ap) / denominator;
            float w = 1f - u - v;

            if (u < -BarycentricEpsilon || v < -BarycentricEpsilon || w < -BarycentricEpsilon)
                return false;

            float surfaceHeight = w * a.Y + u * b.Y + v * c.Y;

            surfacePosition = new Vector3(position.X, surfaceHeight, position.Z);

            verticalDistance = MathF.Abs(position.Y - surfaceHeight);

            return true;
        }


        private static float Cross(Vector2 a, Vector2 b)
        {
            return a.X * b.Y - a.Y * b.X;
        }
    }
}
