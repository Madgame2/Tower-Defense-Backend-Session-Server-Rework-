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

        public NavMeshQuery(NavMesh navMesh)
        {
            _navMesh = navMesh;
        }


        public bool TryFindContainingTriangle(Vector3 position, out int triangleIndex)
        {
            return TryFindContainingTriangle(
                position,
                float.PositiveInfinity,
                out triangleIndex);
        }

        public bool TryFindContainingTriangle(Vector3 position, float maxVerticalDistance, out int triangleIndex)
        {
            triangleIndex = -1;

            if (_navMesh.TriangleCount == 0)
                return false;


            if (maxVerticalDistance < 0f ||
                float.IsNaN(maxVerticalDistance))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maxVerticalDistance));
            }

            if (!float.IsFinite(position.X) ||
                !float.IsFinite(position.Y) ||
                !float.IsFinite(position.Z))
            {
                return false;
            }

            int bestTriangle = -1;

            float bestVerticalDistance = float.PositiveInfinity;

            if (_navMesh.TriangleIndex == null)
            {
                for (int i = 0; i < _navMesh.TriangleCount; i++)
                {
                    if (!TryGetTriangleVerticalDistance(
                    i,
                    position,
                    out float verticalDistance))
                    {
                        continue;
                    }

                    if (verticalDistance > maxVerticalDistance)
                        continue;

                    if (verticalDistance < bestVerticalDistance)
                    {
                        bestVerticalDistance = verticalDistance;
                        bestTriangle = i;
                    }

                    triangleIndex = bestTriangle;
                }
                return bestTriangle >= 0;

            }

            Vector2 positionXZ = new(position.X, position.Z);

            Span<int> candidates = stackalloc int[64];

            int candidateCount = _navMesh.TriangleIndex.QueryPointCandidates(positionXZ, candidates);

            if (candidateCount > candidates.Length)
            {
                int[] rented =
                    ArrayPool<int>.Shared.Rent(candidateCount);

                try
                {
                    int actualCount =
                        _navMesh.TriangleIndex.QueryPointCandidates(
                            positionXZ,
                            rented.AsSpan(0, candidateCount));

                    int count = Math.Min(actualCount, candidateCount);

                    for (int i = 0; i < count; i++)
                    {
                        int candidateTriangle = rented[i];

                        if (!TryGetTriangleVerticalDistance(candidateTriangle, position, out float verticalDistance))
                        {
                            continue;
                        }


                        if (verticalDistance > maxVerticalDistance)
                            continue;

                        if (verticalDistance < bestVerticalDistance)
                        {
                            bestVerticalDistance = verticalDistance;
                            bestTriangle = candidateTriangle;
                        }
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

                    if (!TryGetTriangleVerticalDistance(
                            candidateTriangle,
                            position,
                            out float verticalDistance))
                    {
                        continue;
                    }

                    if (verticalDistance > maxVerticalDistance)
                        continue;

                    if (verticalDistance < bestVerticalDistance)
                    {
                        bestVerticalDistance = verticalDistance;
                        bestTriangle = candidateTriangle;
                    }
                }


            }
            triangleIndex = bestTriangle;

            return bestTriangle >= 0;
        }

        private bool TryGetTriangleVerticalDistance(
       int triangleIndex,
       Vector3 position,
       out float verticalDistance)
        {
            _navMesh.GetTriangleVertices(
                triangleIndex,
                out Vector3 a,
                out Vector3 b,
                out Vector3 c);

            Vector2 p = new(position.X, position.Z);

            Vector2 a2 = new(a.X, a.Z);
            Vector2 b2 = new(b.X, b.Z);
            Vector2 c2 = new(c.X, c.Z);

            Vector2 ab = b2 - a2;
            Vector2 ac = c2 - a2;
            Vector2 ap = p - a2;

            float denominator = Cross(ab, ac);

            // Вырожденный треугольник в проекции XZ.
            if (MathF.Abs(denominator) <= 1e-8f)
            {
                verticalDistance = 0f;
                return false;
            }

            // Барицентрические координаты.
            float u = Cross(ap, ac) / denominator;
            float v = Cross(ab, ap) / denominator;
            float w = 1f - u - v;

            // Проверяем нахождение точки внутри
            // треугольника, включая его границы.
            if (u < -BarycentricEpsilon ||
                v < -BarycentricEpsilon ||
                w < -BarycentricEpsilon)
            {
                verticalDistance = 0f;
                return false;
            }

            // Интерполируем высоту поверхности.
            float surfaceHeight =
                w * a.Y +
                u * b.Y +
                v * c.Y;

            verticalDistance = MathF.Abs(
                position.Y - surfaceHeight);

            return true;
        }


        private static float Cross(Vector2 a, Vector2 b)
        {
            return a.X * b.Y - a.Y * b.X;
        }
    }
}
