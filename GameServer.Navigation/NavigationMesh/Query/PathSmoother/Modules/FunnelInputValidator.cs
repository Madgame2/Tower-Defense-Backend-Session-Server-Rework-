using GameServer.Navigation.NavigationMesh.Query.PathFinder.Model;
using GameServer.Navigation.NavigationMesh.Query.PathSmoother.Geometry;
using GameServer.Navigation.NavigationMesh.Query.PathSmoother.Models;
using GameServer.Navigation.NavigationMesh.Query.PortalBuilder.Models;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using static GameServer.Navigation.NavigationMesh.Query.PathFinder.Model.NavMeshPathCorridor;

namespace GameServer.Navigation.NavigationMesh.Query.PathSmoother.Modules
{
    internal static class FunnelInputValidator
    {
        public static void Validate(NavMesh navMesh, NavMeshPathCorridor corridor, NavMeshPortalSequence portalSequence, Vector3 start)
        {
            ReadOnlySpan<int> triangleIndices = corridor.Triangles;
            ReadOnlySpan<NavMeshTransition> transitions = corridor.Transitions;
            ReadOnlySpan<NavMeshPortal> portals = portalSequence.Portals;

            Vector3 portalStart = portals[0].EdgeStart;

            if (portalStart != start)
                throw new InvalidOperationException("Portal start differs from original start.");

            if (triangleIndices.Length == 0)
                throw new InvalidOperationException("Corridor must contain at least one triangle.");

            if (triangleIndices.Length != transitions.Length + 1)
                throw new InvalidOperationException("Triangle count must equal transition count + 1.");

            if (portals.Length != transitions.Length + 2)
                throw new InvalidOperationException("Portal count must equal transition count + 2.");

            // Проверяем все треугольники коридора.
            for (int i = 0; i < triangleIndices.Length; i++)
            {
                int triangleIndex = triangleIndices[i];

                if (triangleIndex < 0)
                    throw new InvalidOperationException($"Invalid triangle index at corridor position {i}.");

                NavMeshTriangle3 triangle = NavMeshGeometry.ReadTriangle(navMesh, triangleIndex);

                if (!NavMeshGeometry.IsNonDegenerate(triangle))
                    throw new InvalidOperationException($"Triangle {triangleIndex} is invalid or degenerate.");

                ValidateTriangleEdges(navMesh, triangleIndex, triangle);
            }

            // Проверяем координаты всех порталов.
            for (int i = 0; i < portals.Length; i++)
            {
                NavMeshPortal portal = portals[i];

                if (!NavMeshGeometry.IsFinite(portal.EdgeStart) || !NavMeshGeometry.IsFinite(portal.EdgeEnd))
                    throw new InvalidOperationException($"Portal {i} contains invalid coordinates.");
            }

            NavMeshTriangle3 firstTriangle = NavMeshGeometry.ReadTriangle(navMesh, triangleIndices[0]);
            NavMeshTriangle3 lastTriangle = NavMeshGeometry.ReadTriangle(navMesh, triangleIndices[^1]);

            // Начальный и конечный порталы должны быть точками.
            if (!NavMeshGeometry.SamePosition(portals[0].EdgeStart, portals[0].EdgeEnd, firstTriangle.GetScale()))
                throw new InvalidOperationException("Start portal must be degenerate.");

            if (!NavMeshGeometry.SamePosition(portals[^1].EdgeStart, portals[^1].EdgeEnd, lastTriangle.GetScale()))
                throw new InvalidOperationException("Goal portal must be degenerate.");

            // Проверяем, что Start и Goal принадлежат соответствующим треугольникам.
            if (!NavMeshGeometry.IsPointOnTriangle(portals[0].EdgeStart, firstTriangle))
                throw new InvalidOperationException("Start position does not belong to the first corridor triangle.");

            if (!NavMeshGeometry.IsPointOnTriangle(portals[^1].EdgeStart, lastTriangle))
                throw new InvalidOperationException("Goal position does not belong to the last corridor triangle.");

            // Проверяем переходы и геометрию общих рёбер.
            for (int i = 0; i < transitions.Length; i++)
            {
                NavMeshTransition transition = transitions[i];

                if (transition.TriangleA != triangleIndices[i] || transition.TriangleB != triangleIndices[i + 1])
                    throw new InvalidOperationException($"Transition {i} does not match the triangle corridor.");

                if (transition.EdgeA > 2 || transition.EdgeB > 2)
                    throw new InvalidOperationException($"Transition {i} contains an invalid edge index.");

                NavMeshTriangle3 source = NavMeshGeometry.ReadTriangle(navMesh, transition.TriangleA);
                NavMeshTriangle3 destination = NavMeshGeometry.ReadTriangle(navMesh, transition.TriangleB);

                source.GetEdge(transition.EdgeA, out Vector3 sourceStart, out Vector3 sourceEnd, out _);
                destination.GetEdge(transition.EdgeB, out Vector3 destinationStart, out Vector3 destinationEnd, out _);

                float scale = MathF.Max(source.GetScale(), destination.GetScale());
                NavMeshPortal portal = portals[i + 1];

                // Портал должен соответствовать указанному ребру исходного треугольника.
                if (!NavMeshGeometry.SamePosition(portal.EdgeStart, sourceStart, scale) || !NavMeshGeometry.SamePosition(portal.EdgeEnd, sourceEnd, scale))
                    throw new InvalidOperationException($"Portal {i + 1} does not match the source triangle edge.");

                // Рёбра двух треугольников должны совпадать, порядок вершин может быть обратным.
                bool sameDirection = NavMeshGeometry.SamePosition(destinationStart, sourceStart, scale) && NavMeshGeometry.SamePosition(destinationEnd, sourceEnd, scale);
                bool oppositeDirection = NavMeshGeometry.SamePosition(destinationStart, sourceEnd, scale) && NavMeshGeometry.SamePosition(destinationEnd, sourceStart, scale);

                if (!sameDirection && !oppositeDirection)
                {

                    float directError = Vector3.Distance(sourceStart, destinationStart) + Vector3.Distance(sourceEnd, destinationEnd);

                    float reverseError =
                        Vector3.Distance(sourceStart, destinationEnd) +
                        Vector3.Distance(sourceEnd, destinationStart);


                    throw new InvalidOperationException(
                            $"Invalid NavMesh adjacency: " +
                            $"TriangleA={transition.TriangleA}, EdgeA={transition.EdgeA}; " +
                            $"TriangleB={transition.TriangleB}, EdgeB={transition.EdgeB}. " +
                            $"SourceEdge=[{sourceStart} -> {sourceEnd}], " +
                            $"DestinationEdge=[{destinationStart} -> {destinationEnd}]. " +
                            $"DirectError={directError}, ReverseError={reverseError}.");
                }
            }
        }

        private static void ValidateTriangleEdges(NavMesh navMesh, int triangleIndex, NavMeshTriangle3 triangle)
        {
            navMesh.GetTriangleEdge(triangleIndex, 0, out Vector3 a, out Vector3 b);
            navMesh.GetTriangleEdge(triangleIndex, 1, out Vector3 b2, out Vector3 c);
            navMesh.GetTriangleEdge(triangleIndex, 2, out Vector3 c2, out Vector3 a2);

            float scale = triangle.GetScale();

            if (!NavMeshGeometry.SamePosition(a, triangle.A, scale) || !NavMeshGeometry.SamePosition(b, triangle.B, scale))
                throw new InvalidOperationException($"Triangle {triangleIndex} has inconsistent edge 0.");

            if (!NavMeshGeometry.SamePosition(b2, triangle.B, scale) || !NavMeshGeometry.SamePosition(c, triangle.C, scale))
                throw new InvalidOperationException($"Triangle {triangleIndex} has inconsistent edge 1.");

            if (!NavMeshGeometry.SamePosition(c2, triangle.C, scale) || !NavMeshGeometry.SamePosition(a2, triangle.A, scale))
                throw new InvalidOperationException($"Triangle {triangleIndex} has inconsistent edge 2.");
        }
    }
}
