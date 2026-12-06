using GameServer.Navigation.NavigationMesh.Query.PathSmoother.Geometry;
using GameServer.Navigation.NavigationMesh.Query.PathSmoother.Modules.Funnel.Models;
using GameServer.Navigation.NavigationMesh.Query.PathSmoother.Modules.PortalOrientation.Models;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.NavigationMesh.Query.PathSmoother.Modules.Funnel
{
    internal static class FunnelAlgorithm
    {
        private const float AreaEpsilon = 0.000001f;
        private const float PositionEpsilon = 0.000001f;

        public static int Build(ReadOnlySpan<OrientedNavMeshPortal> portals, Span<FunnelCorner> destination)
        {
            if (portals.Length < 2)
                throw new ArgumentException("At least start and goal portals are required.", nameof(portals));

            if (destination.Length < portals.Length)
                throw new ArgumentException("Destination buffer is too small.", nameof(destination));

            int cornerCount = 0;

            // Начальная точка.
            AddCorner(destination, ref cornerCount, portals[0].Left, portals[0].Left3D, 0);

            Vector2 apex = portals[0].Left;
            Vector2 portalLeft = apex;
            Vector2 portalRight = apex;

            int apexIndex = 0;
            int leftIndex = 0;
            int rightIndex = 0;

            for (int i = 1; i < portals.Length; i++)
            {
                OrientedNavMeshPortal portal = portals[i];

                Vector2 newLeft = portal.Left;
                Vector2 newRight = portal.Right;

                // =============================================
                // Обновление правой границы
                // =============================================

                if (AreaSign(apex, portalRight, newRight) <= 0)
                {
                    if (SamePoint(apex, portalRight) || AreaSign(apex, portalLeft, newRight) > 0)
                    {
                        portalRight = newRight;
                        rightIndex = i;
                    }
                    else
                    {
                        // Правая граница пересекла левую.
                        // Левая точка становится обязательным поворотом.

                        OrientedNavMeshPortal cornerPortal = portals[leftIndex];

                        AddCorner(destination, ref cornerCount, portalLeft, cornerPortal.Left3D, leftIndex);

                        apex = portalLeft;
                        apexIndex = leftIndex;

                        portalLeft = apex;
                        portalRight = apex;

                        leftIndex = apexIndex;
                        rightIndex = apexIndex;

                        // Начинаем построение новой воронки.
                        i = apexIndex;
                        continue;
                    }
                }

                // =============================================
                // Обновление левой границы
                // =============================================

                if (AreaSign(apex, portalLeft, newLeft) >= 0)
                {
                    if (SamePoint(apex, portalLeft) || AreaSign(apex, portalRight, newLeft) < 0)
                    {
                        portalLeft = newLeft;
                        leftIndex = i;
                    }
                    else
                    {
                        // Левая граница пересекла правую.
                        // Правая точка становится обязательным поворотом.

                        OrientedNavMeshPortal cornerPortal = portals[rightIndex];

                        AddCorner(destination, ref cornerCount, portalRight, cornerPortal.Right3D, rightIndex);

                        apex = portalRight;
                        apexIndex = rightIndex;

                        portalLeft = apex;
                        portalRight = apex;

                        leftIndex = apexIndex;
                        rightIndex = apexIndex;

                        i = apexIndex;
                        continue;
                    }
                }
            }

            // Конечная точка.
            OrientedNavMeshPortal goalPortal = portals[^1];

            AddCorner(destination, ref cornerCount, goalPortal.Left, goalPortal.Left3D, portals.Length - 1);

            return cornerCount;
        }

        // =====================================================
        // Geometry
        // =====================================================

        private static int AreaSign(Vector2 a, Vector2 b, Vector2 c)
        {
            // Отрицательное направление Cross используется здесь
            // для согласования знаков с нашей семантикой Left / Right.
            float area = -NavMeshGeometry.Cross(b - a, c - a);

            float scale = (b - a).Length() * (c - a).Length();
            float epsilon = AreaEpsilon * MathF.Max(1f, scale);

            if (area > epsilon)
                return 1;

            if (area < -epsilon)
                return -1;

            return 0;
        }

        private static bool SamePoint(Vector2 a, Vector2 b)
        {
            float scale = MathF.Max(1f, MathF.Max(a.Length(), b.Length()));
            float epsilon = PositionEpsilon * scale;

            return Vector2.DistanceSquared(a, b) <= epsilon * epsilon;
        }

        // =====================================================
        // Corner output
        // =====================================================

        private static void AddCorner(Span<FunnelCorner> destination, ref int count, Vector2 position2D, Vector3 position3D, int portalIndex)
        {
            if (count > 0)
            {
                FunnelCorner previous = destination[count - 1];

                if (SamePoint(previous.Position2D, position2D) && SamePoint3D(previous.Position3D, position3D))
                    return;
            }

            if (count >= destination.Length)
                throw new InvalidOperationException("Funnel produced more corners than the destination buffer can hold.");

            destination[count++] = new FunnelCorner(position2D, position3D, portalIndex);
        }

        private static bool SamePoint3D(Vector3 a, Vector3 b)
        {
            float scale = MathF.Max(1f, MathF.Max(a.Length(), b.Length()));
            float epsilon = PositionEpsilon * scale;

            return Vector3.DistanceSquared(a, b) <= epsilon * epsilon;
        }
    }
}
