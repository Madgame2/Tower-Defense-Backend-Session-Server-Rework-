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

        private readonly INavMeshPathFinder _pathFinder;

        public NavMeshQuery(INavMeshPathFinder pathFinder)
        {
            _pathFinder = pathFinder;
        }

        public bool TryGetPath(NavMesh navMesh, Vector3 from, Vector3 to, out NavMeshPath navPath)
        {
            navPath = null;

            if (!TryFindContainingTriangle(navMesh,from, float.PositiveInfinity, out int fromIndex, out Vector3 surfaceStart))
                return false;

            Console.WriteLine($"[FindTriangle] Position: {to}");
            Console.WriteLine($"[FindTriangle] TriangleCount: {navMesh.TriangleCount}");
            Console.WriteLine($"[FindTriangle] HasSpatialIndex: {navMesh.TriangleIndex != null}");

            if (!TryFindContainingTriangle(navMesh,to, float.PositiveInfinity, out int toIndex, out Vector3 surfaceGoal))
                return false;

            if (!_pathFinder.TryFindPath(navMesh,fromIndex, toIndex, surfaceStart, surfaceGoal, out INavMeshPathCorridor navCorridor))
                return false;

            using var corridorOwner = (NavMeshPathCorridor)navCorridor;

            using var portals = NavMeshPortalBuilder.Build(navMesh, corridorOwner, surfaceStart, surfaceGoal);

            navPath = FunnelPathSmoother.Smooth(navMesh, corridorOwner, portals);


            return true;
        }

        public bool TryCalculatePathCost(NavMesh navMesh, Vector3 from, Vector3 to, out float cost)
        {
            cost = float.PositiveInfinity;

            if (!TryFindContainingTriangle(navMesh, from, float.PositiveInfinity, out int fromIndex, out Vector3 surfaceStart))
                return false;

            if (!TryFindContainingTriangle(navMesh, to, float.PositiveInfinity, out int toIndex, out Vector3 surfaceGoal))
                return false;

            return _pathFinder.TryCalculatePathCost(
                navMesh,
                fromIndex,
                toIndex,
                surfaceStart,
                surfaceGoal,
                out cost);
        }

        public bool TryCalculatePathCost(NavMesh navMesh,NavMeshQueryPoint from, NavMeshQueryPoint to, out float cost)
        {
            return _pathFinder.TryCalculatePathCost(navMesh,from.TriangleIndex, to.TriangleIndex, from.Position, to.Position, out cost);
        }

        public bool TryFindContainingTriangle(NavMesh navMesh,Vector3 position, out int triangleIndex)
        {
            return TryFindContainingTriangle(navMesh, position, float.PositiveInfinity, out triangleIndex, out _);
        }

        public bool TryFindContainingTriangle(NavMesh navMesh,Vector3 position, float maxVerticalDistance, out int triangleIndex)
        {
            return TryFindContainingTriangle(navMesh, position, maxVerticalDistance, out triangleIndex, out _);
        }

        public bool TryFindContainingTriangle(NavMesh navMesh, Vector3 position, float maxVerticalDistance, out int triangleIndex, out Vector3 surfacePosition)
        {
            triangleIndex = -1;
            surfacePosition = default;

            if (navMesh.TriangleCount == 0)
                return false;

            if (maxVerticalDistance < 0f || float.IsNaN(maxVerticalDistance))
                throw new ArgumentOutOfRangeException(nameof(maxVerticalDistance));

            if (!float.IsFinite(position.X) || !float.IsFinite(position.Y) || !float.IsFinite(position.Z))
                return false;

            int bestTriangle = -1;
            Vector3 bestSurfacePosition = default;
            float bestVerticalDistance = float.PositiveInfinity;

            bool useSpatialIndex = false; // Только для диагностики

            if (!useSpatialIndex || navMesh.TriangleIndex == null)
            {
                for (int i = 0; i < navMesh.TriangleCount; i++)
                {
                    if (!TryGetTriangleSurfacePosition(navMesh, i, position, out Vector3 candidateSurface, out float verticalDistance))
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

                int candidateCount = navMesh.TriangleIndex.QueryPointCandidates(positionXZ, candidates);

                if (candidateCount > candidates.Length)
                {
                    int[] rented = ArrayPool<int>.Shared.Rent(candidateCount);

                    try
                    {
                        int actualCount = navMesh.TriangleIndex.QueryPointCandidates(positionXZ, rented.AsSpan(0, candidateCount));
                        int count = Math.Min(actualCount, candidateCount);

                        for (int i = 0; i < count; i++)
                        {
                            int candidateTriangle = rented[i];

                            if (!TryGetTriangleSurfacePosition(navMesh, candidateTriangle, position, out Vector3 candidateSurface, out float verticalDistance))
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

                        if (!TryGetTriangleSurfacePosition(navMesh, candidateTriangle, position, out Vector3 candidateSurface, out float verticalDistance))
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

        private bool TryGetTriangleSurfacePosition(NavMesh navMesh,int triangleIndex, Vector3 position, out Vector3 surfacePosition, out float verticalDistance)
        {
            surfacePosition = default;
            verticalDistance = 0f;

            navMesh.GetTriangleVertices(triangleIndex, out Vector3 a, out Vector3 b, out Vector3 c);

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
