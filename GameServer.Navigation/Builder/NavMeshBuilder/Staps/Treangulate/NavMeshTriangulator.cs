using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Approximation.Models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Tracer.Meta;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Tracer.Models;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.Treangulate.Models;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.Treangulate
{
    internal static class NavMeshTriangulator
    {
        private const double GeometryEpsilon = 1e-7;

        private const float RegionBoundaryPositionEpsilon = 0.0001f;
        private const float RegionBoundaryWeldHeightEpsilon = 0.02f;

        public static NavMeshMap Build(ContoursMap source)
        {
            ValidateInput(source);

            List<NavMeshTriangle> triangles = new();
            List<NavMeshRegionRange> regions = new(source.RegionCount);

            for (int regionIndex = 0; regionIndex < source.RegionCount; regionIndex++)
            {
                ContourBoundaryRegionRange region = source.Regions[regionIndex];

                int firstTriangle = triangles.Count;

                TriangulateRegion(source, region, triangles);

                regions.Add(new NavMeshRegionRange
                {
                    RegionId = region.RegionId,
                    FirstTriangle = firstTriangle,
                    TriangleCount = triangles.Count - firstTriangle
                });
            }

            NavMeshMap result = new();

            try
            {
                result.VertexCount = source.VertexCount;
                result.Vertices = Rent<TracedContourVertex>(result.VertexCount);

                if (result.VertexCount > 0)
                {
                    Array.Copy(source.Vertices, 0, result.Vertices, 0, result.VertexCount);
                }

                // Объединяем вершины соседних регионов.
                StitchRegionBoundaries(source, result.Vertices, triangles);

                // После объединения вершин обычный поиск общих рёбер
                // автоматически обнаружит связи между регионами.
                List<NavMeshTriangleConnection> connections = BuildTriangleConnections(triangles);

                result.TriangleCount = triangles.Count;
                result.Triangles = Rent<NavMeshTriangle>(result.TriangleCount);

                for (int i = 0; i < result.TriangleCount; i++)
                    result.Triangles[i] = triangles[i];

                result.RegionCount = regions.Count;
                result.Regions = Rent<NavMeshRegionRange>(result.RegionCount);

                for (int i = 0; i < result.RegionCount; i++)
                    result.Regions[i] = regions[i];

                result.ConnectionCount = connections.Count;
                result.Connections = Rent<NavMeshTriangleConnection>(result.ConnectionCount);

                for (int i = 0; i < result.ConnectionCount; i++)
                    result.Connections[i] = connections[i];

                return result;
            }
            catch
            {
                result.Dispose();
                throw;
            }
        }

        private static void StitchRegionBoundaries(
    ContoursMap source,
    TracedContourVertex[] vertices,
    List<NavMeshTriangle> triangles)
        {
            if (source.ConnectionCount == 0)
                return;

            int vertexCount = source.VertexCount;

            int[] nextVertex = null;
            int[] parents = null;
            int[] groupCounts = null;
            Vector3[] positionSums = null;

            try
            {
                nextVertex = ArrayPool<int>.Shared.Rent(Math.Max(1, vertexCount));
                parents = ArrayPool<int>.Shared.Rent(Math.Max(1, vertexCount));
                groupCounts = ArrayPool<int>.Shared.Rent(Math.Max(1, vertexCount));
                positionSums = ArrayPool<Vector3>.Shared.Rent(Math.Max(1, vertexCount));

                Array.Fill(nextVertex, -1, 0, vertexCount);

                for (int i = 0; i < vertexCount; i++)
                    parents[i] = i;

                Array.Clear(groupCounts, 0, vertexCount);
                Array.Clear(positionSums, 0, vertexCount);

                BuildNextVertexLookup(source, nextVertex);

                // Строим индекс рёбер до изменения индексов вершин.
                Dictionary<EdgeKey, TriangleEdgeReference> edgeToTriangle =
                    new(triangles.Count * 3);

                List<NavMeshTriangleConnection> ignoredConnections = new(triangles.Count);

                BuildTriangleEdgeLookup(triangles, edgeToTriangle, ignoredConnections);

                for (int i = 0; i < source.ConnectionCount; i++)
                {
                    ContourBoundaryConnection connection = source.Connections[i];

                    TriangleEdgeReference edgeA = ResolveFaceTriangle(
                        connection.FaceA,
                        nextVertex,
                        edgeToTriangle);

                    TriangleEdgeReference edgeB = ResolveFaceTriangle(
                        connection.FaceB,
                        nextVertex,
                        edgeToTriangle);

                    if (edgeA.TriangleIndex == edgeB.TriangleIndex)
                    {
                        throw new InvalidOperationException(
                            $"Region boundary connects triangle {edgeA.TriangleIndex} to itself.");
                    }

                    NavMeshTriangle triangleA = triangles[edgeA.TriangleIndex];
                    NavMeshTriangle triangleB = triangles[edgeB.TriangleIndex];

                    GetTriangleEdgeVertices(triangleA, edgeA.EdgeIndex, out int aStart, out int aEnd);
                    GetTriangleEdgeVertices(triangleB, edgeB.EdgeIndex, out int bStart, out int bEnd);

                    Vector3 positionAStart = vertices[aStart].Position;
                    Vector3 positionAEnd = vertices[aEnd].Position;

                    Vector3 positionBStart = vertices[bStart].Position;
                    Vector3 positionBEnd = vertices[bEnd].Position;

                    bool sameDirection =
                        SameXZ(positionAStart, positionBStart, RegionBoundaryPositionEpsilon) &&
                        SameXZ(positionAEnd, positionBEnd, RegionBoundaryPositionEpsilon);

                    bool oppositeDirection =
                        SameXZ(positionAStart, positionBEnd, RegionBoundaryPositionEpsilon) &&
                        SameXZ(positionAEnd, positionBStart, RegionBoundaryPositionEpsilon);

                    if (sameDirection == oppositeDirection)
                    {
                        throw new InvalidOperationException(
                            $"Cannot stitch region boundary. " +
                            $"FaceA={connection.FaceA}, FaceB={connection.FaceB}, " +
                            $"TriangleA={edgeA.TriangleIndex}, TriangleB={edgeB.TriangleIndex}. " +
                            $"The boundary edges do not have matching XZ endpoints.");
                    }

                    int bStartMatched = sameDirection ? bStart : bEnd;
                    int bEndMatched = sameDirection ? bEnd : bStart;

                    ValidateWeldHeight(
                        vertices[aStart],
                        vertices[bStartMatched],
                        connection.FaceA,
                        connection.FaceB);

                    ValidateWeldHeight(
                        vertices[aEnd],
                        vertices[bEndMatched],
                        connection.FaceA,
                        connection.FaceB);

                    // Обе пары вершин получают одного общего представителя.
                    UnionVertices(parents, aStart, bStartMatched);
                    UnionVertices(parents, aEnd, bEndMatched);
                }

                // Вычисляем средние координаты всех объединённых групп.
                for (int i = 0; i < vertexCount; i++)
                {
                    int root = FindVertexRoot(parents, i);

                    positionSums[root] += vertices[i].Position;
                    groupCounts[root]++;
                }

                for (int i = 0; i < vertexCount; i++)
                {
                    if (groupCounts[i] == 0)
                        continue;

                    TracedContourVertex vertex = vertices[i];

                    vertex.Position = positionSums[i] / groupCounts[i];

                    vertices[i] = vertex;
                }

                // Переписываем индексы вершин всех треугольников.
                // Теперь соседние регионы действительно используют
                // одинаковые индексы общих вершин.
                for (int i = 0; i < triangles.Count; i++)
                {
                    NavMeshTriangle triangle = triangles[i];

                    triangle.A = FindVertexRoot(parents, triangle.A);
                    triangle.B = FindVertexRoot(parents, triangle.B);
                    triangle.C = FindVertexRoot(parents, triangle.C);

                    triangles[i] = triangle;
                }
            }
            finally
            {
                if (nextVertex != null)
                    ArrayPool<int>.Shared.Return(nextVertex);

                if (parents != null)
                    ArrayPool<int>.Shared.Return(parents);

                if (groupCounts != null)
                    ArrayPool<int>.Shared.Return(groupCounts);

                if (positionSums != null)
                    ArrayPool<Vector3>.Shared.Return(positionSums);
            }
        }

        private static void BuildNextVertexLookup(ContoursMap source, int[] nextVertex)
        {
            for (int contourIndex = 0; contourIndex < source.ContourCount; contourIndex++)
            {
                ContourBoundaryContourRange contour = source.Contours[contourIndex];

                for (int i = 0; i < contour.VertexCount; i++)
                {
                    int face = contour.FirstVertex + i;
                    nextVertex[face] = contour.FirstVertex + ((i + 1) % contour.VertexCount);
                }
            }
        }

        private static void BuildTriangleEdgeLookup(
    List<NavMeshTriangle> triangles,
    Dictionary<EdgeKey, TriangleEdgeReference> edgeToTriangle,
    List<NavMeshTriangleConnection> internalConnections)
        {
            for (int triangleIndex = 0; triangleIndex < triangles.Count; triangleIndex++)
            {
                NavMeshTriangle triangle = triangles[triangleIndex];

                RegisterTriangleEdge(edgeToTriangle, triangle.A, triangle.B, triangleIndex, 0, internalConnections);
                RegisterTriangleEdge(edgeToTriangle, triangle.B, triangle.C, triangleIndex, 1, internalConnections);
                RegisterTriangleEdge(edgeToTriangle, triangle.C, triangle.A, triangleIndex, 2, internalConnections);
            }
        }

        private static void GetTriangleEdgeVertices(
    NavMeshTriangle triangle,
    int edgeIndex,
    out int startVertex,
    out int endVertex)
        {
            switch (edgeIndex)
            {
                case 0:
                    startVertex = triangle.A;
                    endVertex = triangle.B;
                    break;

                case 1:
                    startVertex = triangle.B;
                    endVertex = triangle.C;
                    break;

                case 2:
                    startVertex = triangle.C;
                    endVertex = triangle.A;
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(edgeIndex));
            }
        }

        private static void ValidateWeldHeight(
    TracedContourVertex first,
    TracedContourVertex second,
    int faceA,
    int faceB)
        {
            float difference = MathF.Abs(first.Position.Y - second.Position.Y);

            if (difference > RegionBoundaryWeldHeightEpsilon)
            {
                throw new InvalidOperationException(
                    $"Region boundary height difference exceeds weld tolerance. " +
                    $"FaceA={faceA}, FaceB={faceB}, " +
                    $"FirstHeight={first.Position.Y}, SecondHeight={second.Position.Y}, " +
                    $"Difference={difference}, Tolerance={RegionBoundaryWeldHeightEpsilon}.");
            }
        }

        private static void UnionVertices(int[] parents, int first, int second)
        {
            int firstRoot = FindVertexRoot(parents, first);
            int secondRoot = FindVertexRoot(parents, second);

            if (firstRoot == secondRoot)
                return;

            if (firstRoot < secondRoot)
                parents[secondRoot] = firstRoot;
            else
                parents[firstRoot] = secondRoot;
        }

        private static int FindVertexRoot(int[] parents, int index)
        {
            int root = index;

            while (parents[root] != root)
                root = parents[root];

            while (parents[index] != index)
            {
                int next = parents[index];
                parents[index] = root;
                index = next;
            }

            return root;
        }

        private static bool SameXZ(Vector3 a, Vector3 b, float epsilon)
        {
            float dx = a.X - b.X;
            float dz = a.Z - b.Z;

            return dx * dx + dz * dz <= epsilon * epsilon;
        }

        private static void ValidateInput(ContoursMap source)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            if (source.RegionCount < 0 ||
                source.ContourCount < 0 ||
                source.VertexCount < 0 ||
                source.ConnectionCount < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(source),
                    "ContoursMap contains a negative element count.");
            }

            if (source.RegionCount > 0 &&
                (source.Regions == null ||
                 source.Regions.Length < source.RegionCount))
            {
                throw new ArgumentException(
                    "ContoursMap.Regions is smaller than RegionCount.",
                    nameof(source));
            }

            if (source.ContourCount > 0 &&
                (source.Contours == null ||
                 source.Contours.Length < source.ContourCount))
            {
                throw new ArgumentException(
                    "ContoursMap.Contours is smaller than ContourCount.",
                    nameof(source));
            }

            if (source.VertexCount > 0 &&
                (source.Vertices == null ||
                 source.Vertices.Length < source.VertexCount))
            {
                throw new ArgumentException(
                    "ContoursMap.Vertices is smaller than VertexCount.",
                    nameof(source));
            }

            if (source.ConnectionCount > 0 &&
                (source.Connections == null ||
                 source.Connections.Length < source.ConnectionCount))
            {
                throw new ArgumentException(
                    "ContoursMap.Connections is smaller than ConnectionCount.",
                    nameof(source));
            }
        }

        private static void TriangulateRegion(
            ContoursMap source,
            ContourBoundaryRegionRange region,
            List<NavMeshTriangle> output)
        {
            if (region.FirstContour < 0 ||
                region.ContourCount < 0 ||
                region.FirstContour > source.ContourCount - region.ContourCount)
            {
                throw new InvalidOperationException(
                    $"Region {region.RegionId} has an invalid contour range.");
            }

            List<int> outerContourIndices = new();
            List<int> holeContourIndices = new();

            for (int i = 0; i < region.ContourCount; i++)
            {
                int contourIndex = region.FirstContour + i;
                ContourBoundaryContourRange contour =
                    source.Contours[contourIndex];

                ValidateContour(source, contour, contourIndex);

                switch (contour.Type)
                {
                    case TracedContourType.Outer:
                        outerContourIndices.Add(contourIndex);
                        break;

                    case TracedContourType.Hole:
                        holeContourIndices.Add(contourIndex);
                        break;

                    default:
                        throw new InvalidOperationException(
                            $"Contour {contourIndex} has an unknown contour type.");
                }
            }

            if (outerContourIndices.Count == 0)
            {
                if (holeContourIndices.Count == 0)
                    return;

                throw new InvalidOperationException(
                    $"Region {region.RegionId} contains holes but has no outer contour.");
            }

            List<int>[] holesByOuter =
                new List<int>[outerContourIndices.Count];

            for (int i = 0; i < holesByOuter.Length; i++)
                holesByOuter[i] = new List<int>();

            // Каждое отверстие относится к самому маленькому Outer,
            // который содержит его первую вершину.
            for (int holeListIndex = 0;
                 holeListIndex < holeContourIndices.Count;
                 holeListIndex++)
            {
                int holeContourIndex =
                    holeContourIndices[holeListIndex];

                ContourBoundaryContourRange holeContour =
                    source.Contours[holeContourIndex];

                Vector3 sample =
                    source.Vertices[holeContour.FirstVertex].Position;

                int bestOuterIndex = -1;
                double bestOuterArea = double.PositiveInfinity;

                for (int outerListIndex = 0;
                     outerListIndex < outerContourIndices.Count;
                     outerListIndex++)
                {
                    ContourBoundaryContourRange outerContour =
                        source.Contours[outerContourIndices[outerListIndex]];

                    if (!PointInContour(
                            source.Vertices,
                            outerContour,
                            sample))
                    {
                        continue;
                    }

                    double area = Math.Abs(ContourSignedArea(
                        source.Vertices,
                        outerContour));

                    if (area < bestOuterArea)
                    {
                        bestOuterArea = area;
                        bestOuterIndex = outerListIndex;
                    }
                }

                if (bestOuterIndex < 0)
                {
                    throw new InvalidOperationException(
                        $"Hole contour {holeContourIndex} is not contained by " +
                        $"any outer contour of region {region.RegionId}.");
                }

                holesByOuter[bestOuterIndex].Add(holeContourIndex);
            }

            // Обрабатываем каждый внешний контур со своими отверстиями.
            for (int outerListIndex = 0;
                 outerListIndex < outerContourIndices.Count;
                 outerListIndex++)
            {
                int outerContourIndex =
                    outerContourIndices[outerListIndex];

                ContourBoundaryContourRange outerContour =
                    source.Contours[outerContourIndex];

                // В XZ-проекции внешний контур приводим к часовой
                // ориентации. Тогда порядок A-B-C даёт нормаль +Y.
                List<int> polygon = BuildRing(
                    source,
                    outerContour,
                    clockwise: true);

                List<List<int>> holeRings = new();

                List<int> assignedHoleIndices =
                    holesByOuter[outerListIndex];

                for (int i = 0; i < assignedHoleIndices.Count; i++)
                {
                    int holeContourIndex = assignedHoleIndices[i];
                    ContourBoundaryContourRange holeContour =
                        source.Contours[holeContourIndex];

                    // Отверстия имеют противоположную ориентацию.
                    holeRings.Add(BuildRing(
                        source,
                        holeContour,
                        clockwise: false));
                }

                if (holeRings.Count > 1)
                {
                    holeRings.Sort((a, b) =>
                        GetRightmostX(source.Vertices, b).CompareTo(
                            GetRightmostX(source.Vertices, a)));
                }

                // Неизменяемый исходный Outer нужен для проверки видимости
                // перемычек. polygon ниже постепенно расширяется отверстиями.
                List<int> outerRing = new(polygon);

                List<List<int>> allRings = new(holeRings.Count + 1)
                {
                    outerRing
                };
                allRings.AddRange(holeRings);

                List<Bridge> bridges = new(holeRings.Count);

                for (int i = 0; i < holeRings.Count; i++)
                {
                    BridgeHole(
                        source.Vertices,
                        polygon,
                        holeRings[i],
                        outerRing,
                        allRings,
                        bridges);
                }

                EarClip(
                    source.Vertices,
                    polygon,
                    region.RegionId,
                    output);
            }
        }

        private static void ValidateContour(
            ContoursMap source,
            ContourBoundaryContourRange contour,
            int contourIndex)
        {
            if (contour.VertexCount < 3)
            {
                throw new InvalidOperationException(
                    $"Contour {contourIndex} contains less than 3 vertices.");
            }

            if (contour.FirstVertex < 0 ||
                contour.FirstVertex > source.VertexCount - contour.VertexCount)
            {
                throw new InvalidOperationException(
                    $"Contour {contourIndex} has an invalid vertex range.");
            }

            double area = Math.Abs(ContourSignedArea(source.Vertices, contour));
            if (area <= GeometryEpsilon)
            {
                throw new InvalidOperationException(
                    $"Contour {contourIndex} has zero area in XZ projection.");
            }
        }

        private static List<int> BuildRing(
            ContoursMap source,
            ContourBoundaryContourRange contour,
            bool clockwise)
        {
            List<int> result = new(contour.VertexCount);

            for (int i = 0; i < contour.VertexCount; i++)
                result.Add(contour.FirstVertex + i);

            double area = ContourSignedArea(source.Vertices, contour);
            bool sourceClockwise = area < 0.0;

            if (sourceClockwise != clockwise)
                result.Reverse();

            return result;
        }

        private static double ContourSignedArea(
            TracedContourVertex[] vertices,
            ContourBoundaryContourRange contour)
        {
            double area = 0.0;

            for (int i = 0; i < contour.VertexCount; i++)
            {
                int currentIndex = contour.FirstVertex + i;
                int nextIndex = contour.FirstVertex +
                    ((i + 1) % contour.VertexCount);

                Vector3 current = vertices[currentIndex].Position;
                Vector3 next = vertices[nextIndex].Position;

                area += (double)current.X * next.Z -
                        (double)next.X * current.Z;
            }

            return area * 0.5;
        }

        private static double GetRightmostX(
            TracedContourVertex[] vertices,
            List<int> ring)
        {
            double result = double.NegativeInfinity;

            for (int i = 0; i < ring.Count; i++)
            {
                double x = vertices[ring[i]].Position.X;
                if (x > result)
                    result = x;
            }

            return result;
        }

        private static bool PointInContour(
            TracedContourVertex[] vertices,
            ContourBoundaryContourRange contour,
            Vector3 point)
        {
            bool inside = false;

            for (int i = 0; i < contour.VertexCount; i++)
            {
                Vector3 a = vertices[
                    contour.FirstVertex + i].Position;

                Vector3 b = vertices[
                    contour.FirstVertex + ((i + 1) % contour.VertexCount)].Position;

                if (PointOnSegmentXZ(point, a, b))
                    return true;

                bool crosses = (a.Z > point.Z) != (b.Z > point.Z);
                if (!crosses)
                    continue;

                double intersectionX =
                    a.X + ((double)point.Z - a.Z) *
                    ((double)b.X - a.X) / ((double)b.Z - a.Z);

                if (point.X < intersectionX)
                    inside = !inside;
            }

            return inside;
        }

        private static bool PointInRing(
            TracedContourVertex[] vertices,
            List<int> ring,
            Vector3 point)
        {
            bool inside = false;

            for (int i = 0; i < ring.Count; i++)
            {
                Vector3 a = vertices[ring[i]].Position;
                Vector3 b = vertices[ring[(i + 1) % ring.Count]].Position;

                if (PointOnSegmentXZ(point, a, b))
                    return true;

                bool crosses = (a.Z > point.Z) != (b.Z > point.Z);
                if (!crosses)
                    continue;

                double intersectionX =
                    a.X + ((double)point.Z - a.Z) *
                    ((double)b.X - a.X) / ((double)b.Z - a.Z);

                if (point.X < intersectionX)
                    inside = !inside;
            }

            return inside;
        }

        private static void BridgeHole(
            TracedContourVertex[] vertices,
            List<int> currentPolygon,
            List<int> hole,
            List<int> outerRing,
            List<List<int>> allRings,
            List<Bridge> bridges)
        {
            int bestPolygonIndex = -1;
            int bestHoleIndex = -1;
            double bestDistanceSquared = double.PositiveInfinity;

            for (int holeIndex = 0;
                 holeIndex < hole.Count;
                 holeIndex++)
            {
                Vector3 holePoint =
                    vertices[hole[holeIndex]].Position;

                for (int polygonIndex = 0;
                     polygonIndex < currentPolygon.Count;
                     polygonIndex++)
                {
                    Vector3 polygonPoint =
                        vertices[currentPolygon[polygonIndex]].Position;

                    if (SameXZ(holePoint, polygonPoint))
                        continue;

                    double dx = (double)holePoint.X - polygonPoint.X;
                    double dz = (double)holePoint.Z - polygonPoint.Z;
                    double distanceSquared = dx * dx + dz * dz;

                    if (distanceSquared >= bestDistanceSquared)
                        continue;

                    if (!IsBridgeVisible(
                            vertices,
                            polygonPoint,
                            holePoint,
                            outerRing,
                            allRings,
                            bridges))
                    {
                        continue;
                    }

                    bestDistanceSquared = distanceSquared;
                    bestPolygonIndex = polygonIndex;
                    bestHoleIndex = holeIndex;
                }
            }

            if (bestPolygonIndex < 0 || bestHoleIndex < 0)
            {
                throw new InvalidOperationException(
                    "Could not find a visible bridge from a hole to its outer contour.");
            }

            int polygonVertex = currentPolygon[bestPolygonIndex];
            int holeVertex = hole[bestHoleIndex];

            bridges.Add(new Bridge(polygonVertex, holeVertex));

            // Вставляем отверстие в обход внешнего контура.
            // Концы перемычки повторяются: P -> H ... H -> P.
            List<int> merged = new(
                currentPolygon.Count + hole.Count + 2);

            for (int i = 0; i <= bestPolygonIndex; i++)
                merged.Add(currentPolygon[i]);

            for (int i = 0; i <= hole.Count; i++)
                merged.Add(hole[(bestHoleIndex + i) % hole.Count]);

            merged.Add(polygonVertex);

            for (int i = bestPolygonIndex + 1;
                 i < currentPolygon.Count;
                 i++)
            {
                merged.Add(currentPolygon[i]);
            }

            currentPolygon.Clear();
            currentPolygon.AddRange(merged);
        }

        private static bool IsBridgeVisible(
            TracedContourVertex[] vertices,
            Vector3 a,
            Vector3 b,
            List<int> outerRing,
            List<List<int>> allRings,
            List<Bridge> bridges)
        {
            // Проверяем, что середина перемычки находится внутри области:
            // внутри Outer и вне всех Hole.
            Vector3 midpoint = new(
                (a.X + b.X) * 0.5f,
                (a.Y + b.Y) * 0.5f,
                (a.Z + b.Z) * 0.5f);

            if (!PointInRing(vertices, outerRing, midpoint))
                return false;

            for (int ringIndex = 1;
                 ringIndex < allRings.Count;
                 ringIndex++)
            {
                if (PointInRing(vertices, allRings[ringIndex], midpoint))
                    return false;
            }

            // Перемычка не должна пересекать исходные границы.
            for (int ringIndex = 0;
                 ringIndex < allRings.Count;
                 ringIndex++)
            {
                List<int> ring = allRings[ringIndex];

                for (int i = 0; i < ring.Count; i++)
                {
                    Vector3 c = vertices[ring[i]].Position;
                    Vector3 d = vertices[ring[(i + 1) % ring.Count]].Position;

                    if (SharesEndpoint(a, b, c, d))
                    {
                        if (HasOverlapBeyondSharedEndpoint(a, b, c, d))
                            return false;

                        continue;
                    }

                    if (SegmentsIntersectXZ(a, b, c, d))
                        return false;
                }
            }

            // Не допускаем пересечения с перемычками, построенными ранее.
            for (int i = 0; i < bridges.Count; i++)
            {
                Vector3 c = vertices[bridges[i].A].Position;
                Vector3 d = vertices[bridges[i].B].Position;

                if (SharesEndpoint(a, b, c, d))
                {
                    if (HasOverlapBeyondSharedEndpoint(a, b, c, d))
                        return false;

                    continue;
                }

                if (SegmentsIntersectXZ(a, b, c, d))
                    return false;
            }

            return true;
        }

        private static bool SharesEndpoint(
            Vector3 a,
            Vector3 b,
            Vector3 c,
            Vector3 d)
        {
            return SameXZ(a, c) || SameXZ(a, d) ||
                   SameXZ(b, c) || SameXZ(b, d);
        }

        private static bool HasOverlapBeyondSharedEndpoint(
            Vector3 a,
            Vector3 b,
            Vector3 c,
            Vector3 d)
        {
            return
                (PointOnSegmentXZ(c, a, b) && !SameXZ(c, a) && !SameXZ(c, b)) ||
                (PointOnSegmentXZ(d, a, b) && !SameXZ(d, a) && !SameXZ(d, b)) ||
                (PointOnSegmentXZ(a, c, d) && !SameXZ(a, c) && !SameXZ(a, d)) ||
                (PointOnSegmentXZ(b, c, d) && !SameXZ(b, c) && !SameXZ(b, d));
        }

        private static void EarClip(
            TracedContourVertex[] vertices,
            List<int> polygon,
            int regionId,
            List<NavMeshTriangle> output)
        {
            List<int> active = new(polygon);

            if (active.Count < 3)
                throw new InvalidOperationException(
                    $"Region {regionId} produced a polygon with less than 3 vertices.");

            int safetyCounter = 0;
            int safetyLimit = checked(active.Count * active.Count * 2);

            while (active.Count > 3)
            {
                // Теперь ищем лучшее допустимое ухо,
                // а не первое найденное.
                if (!TryFindBestEar(
                        vertices,
                        active,
                        out int earIndex))
                {
                    throw new InvalidOperationException(
                        $"Ear clipping failed for region {regionId}. " +
                        "The contour may be self-intersecting, degenerate, " +
                        "or contain an unsupported hole configuration.");
                }

                int count = active.Count;

                int previousIndex = (earIndex + count - 1) % count;
                int nextIndex = (earIndex + 1) % count;

                int previous = active[previousIndex];
                int current = active[earIndex];
                int next = active[nextIndex];

                output.Add(new NavMeshTriangle
                {
                    A = previous,
                    B = current,
                    C = next
                });

                active.RemoveAt(earIndex);

                safetyCounter++;

                if (safetyCounter > safetyLimit)
                {
                    throw new InvalidOperationException(
                        $"Ear clipping exceeded its iteration limit for region {regionId}.");
                }
            }

            Vector3 finalA = vertices[active[0]].Position;
            Vector3 finalB = vertices[active[1]].Position;
            Vector3 finalC = vertices[active[2]].Position;

            if (CrossXZ(finalA, finalB, finalC) >= -GeometryEpsilon)
            {
                throw new InvalidOperationException(
                    $"Final triangle of region {regionId} is degenerate or has invalid winding.");
            }

            output.Add(new NavMeshTriangle
            {
                A = active[0],
                B = active[1],
                C = active[2]
            });
        }

        private const double EarScoreEpsilon = 1e-10;

        private static bool TryFindBestEar(
            TracedContourVertex[] vertices,
            List<int> polygon,
            out int bestEarIndex)
        {
            bestEarIndex = -1;

            double bestMinimumAngle = double.NegativeInfinity;
            double bestQuality = double.NegativeInfinity;
            double bestDiagonalLengthSquared = double.PositiveInfinity;

            int count = polygon.Count;

            for (int i = 0; i < count; i++)
            {
                int previousIndex = (i + count - 1) % count;
                int nextIndex = (i + 1) % count;

                int previous = polygon[previousIndex];
                int current = polygon[i];
                int next = polygon[nextIndex];

                Vector3 a = vertices[previous].Position;
                Vector3 b = vertices[current].Position;
                Vector3 c = vertices[next].Position;

                // 1. Проверяем выпуклость.
                if (CrossXZ(a, b, c) >= -GeometryEpsilon)
                    continue;

                // 2. Проверяем, что новая диагональ не пересекает полигон.
                if (!IsDiagonalClear(
                        vertices,
                        polygon,
                        previousIndex,
                        nextIndex,
                        a,
                        c))
                {
                    continue;
                }

                // 3. Проверяем, что внутри треугольника нет других вершин.
                bool containsVertex = false;

                for (int j = 0; j < count; j++)
                {
                    if (j == previousIndex ||
                        j == i ||
                        j == nextIndex)
                    {
                        continue;
                    }

                    Vector3 point = vertices[polygon[j]].Position;

                    // Учитываем повторные вершины,
                    // появившиеся при объединении отверстий.
                    if (SameXZ(point, a) ||
                        SameXZ(point, b) ||
                        SameXZ(point, c))
                    {
                        continue;
                    }

                    if (PointInTriangleInclusiveXZ(point, a, b, c))
                    {
                        containsVertex = true;
                        break;
                    }
                }

                if (containsVertex)
                    continue;

                // 4. Вычисляем качество треугольника.
                if (!TryCalculateEarScore(
                        a,
                        b,
                        c,
                        out double minimumAngle,
                        out double quality,
                        out double diagonalLengthSquared))
                {
                    continue;
                }

                // 5. Сравниваем с лучшим найденным ухом.
                if (!IsBetterEar(
                        minimumAngle,
                        quality,
                        diagonalLengthSquared,
                        bestMinimumAngle,
                        bestQuality,
                        bestDiagonalLengthSquared,
                        bestEarIndex))
                {
                    continue;
                }

                bestEarIndex = i;

                bestMinimumAngle = minimumAngle;
                bestQuality = quality;
                bestDiagonalLengthSquared = diagonalLengthSquared;
            }

            return bestEarIndex >= 0;
        }

        private static bool IsBetterEar(
    double minimumAngle,
    double quality,
    double diagonalLengthSquared,
    double bestMinimumAngle,
    double bestQuality,
    double bestDiagonalLengthSquared,
    int bestEarIndex)
        {
            // Первый найденный допустимый кандидат.
            if (bestEarIndex < 0)
                return true;

            // Приоритет №1: максимальный минимальный угол.
            if (minimumAngle >
                bestMinimumAngle + EarScoreEpsilon)
            {
                return true;
            }

            if (minimumAngle <
                bestMinimumAngle - EarScoreEpsilon)
            {
                return false;
            }

            // Приоритет №2: максимальное качество треугольника.
            if (quality >
                bestQuality + EarScoreEpsilon)
            {
                return true;
            }

            if (quality <
                bestQuality - EarScoreEpsilon)
            {
                return false;
            }

            // Приоритет №3: более короткая диагональ.
            return diagonalLengthSquared <
                   bestDiagonalLengthSquared - EarScoreEpsilon;
        }

        private static bool TryCalculateEarScore(
    Vector3 a,
    Vector3 b,
    Vector3 c,
    out double minimumAngle,
    out double quality,
    out double diagonalLengthSquared)
        {
            minimumAngle = 0.0;
            quality = 0.0;
            diagonalLengthSquared = 0.0;

            double abSquared = DistanceSquaredXZ(a, b);
            double bcSquared = DistanceSquaredXZ(b, c);
            double caSquared = DistanceSquaredXZ(c, a);

            // Не допускаем вырожденные треугольники.
            double minLengthSquared =
                GeometryEpsilon * GeometryEpsilon;

            if (abSquared <= minLengthSquared ||
                bcSquared <= minLengthSquared ||
                caSquared <= minLengthSquared)
            {
                return false;
            }

            double twiceArea = Math.Abs(CrossXZ(a, b, c));

            if (twiceArea <= GeometryEpsilon)
                return false;

            // Вычисляем внутренние углы через теорему косинусов.
            double angleA = CalculateAngle(
                abSquared,
                caSquared,
                bcSquared);

            double angleB = CalculateAngle(
                abSquared,
                bcSquared,
                caSquared);

            double angleC = CalculateAngle(
                bcSquared,
                caSquared,
                abSquared);

            minimumAngle = Math.Min(
                angleA,
                Math.Min(angleB, angleC));

            // Нормализованное качество треугольника.
            quality =
                (2.0 * Math.Sqrt(3.0) * twiceArea) /
                (abSquared + bcSquared + caSquared);

            // Новая диагональ образуется между A и C.
            diagonalLengthSquared = caSquared;

            return !double.IsNaN(minimumAngle) &&
                   !double.IsInfinity(minimumAngle) &&
                   !double.IsNaN(quality) &&
                   !double.IsInfinity(quality);
        }

        private static double CalculateAngle(
    double side1Squared,
    double side2Squared,
    double oppositeSideSquared)
        {
            double denominator =
                2.0 * Math.Sqrt(side1Squared * side2Squared);

            double cosine =
                (side1Squared + side2Squared - oppositeSideSquared) /
                denominator;

            // Защита от погрешностей вычислений с плавающей точкой.
            cosine = Math.Max(-1.0, Math.Min(1.0, cosine));

            return Math.Acos(cosine);
        }

        private static double DistanceSquaredXZ(
            Vector3 a,
            Vector3 b)
        {
            double dx = (double)a.X - b.X;
            double dz = (double)a.Z - b.Z;

            return dx * dx + dz * dz;
        }

        private static bool IsDiagonalClear(
            TracedContourVertex[] vertices,
            List<int> polygon,
            int previousIndex,
            int nextIndex,
            Vector3 a,
            Vector3 b)
        {
            for (int i = 0; i < polygon.Count; i++)
            {
                int next = (i + 1) % polygon.Count;

                if (i == previousIndex ||
                    next == previousIndex ||
                    i == nextIndex ||
                    next == nextIndex)
                {
                    continue;
                }

                Vector3 c = vertices[polygon[i]].Position;
                Vector3 d = vertices[polygon[next]].Position;

                if (SharesEndpoint(a, b, c, d))
                {
                    if (HasOverlapBeyondSharedEndpoint(a, b, c, d))
                        return false;

                    continue;
                }

                if (SegmentsIntersectXZ(a, b, c, d))
                    return false;
            }

            return true;
        }

        private static bool PointInTriangleInclusiveXZ(
            Vector3 point,
            Vector3 a,
            Vector3 b,
            Vector3 c)
        {
            // Треугольник имеет clockwise winding в XZ.
            double ab = CrossXZ(a, b, point);
            double bc = CrossXZ(b, c, point);
            double ca = CrossXZ(c, a, point);

            return ab <= GeometryEpsilon &&
                   bc <= GeometryEpsilon &&
                   ca <= GeometryEpsilon;
        }


        private static List<NavMeshTriangleConnection> BuildTriangleConnections(
    List<NavMeshTriangle> triangles)
        {
            Dictionary<EdgeKey, TriangleEdgeReference> edgeToTriangle =
                new(triangles.Count * 3);

            List<NavMeshTriangleConnection> connections =
                new(triangles.Count);

            for (int triangleIndex = 0; triangleIndex < triangles.Count; triangleIndex++)
            {
                NavMeshTriangle triangle = triangles[triangleIndex];

                RegisterTriangleEdge(
                    edgeToTriangle,
                    triangle.A,
                    triangle.B,
                    triangleIndex,
                    0,
                    connections);

                RegisterTriangleEdge(
                    edgeToTriangle,
                    triangle.B,
                    triangle.C,
                    triangleIndex,
                    1,
                    connections);

                RegisterTriangleEdge(
                    edgeToTriangle,
                    triangle.C,
                    triangle.A,
                    triangleIndex,
                    2,
                    connections);
            }

            return connections;
        }


        private static TriangleEdgeReference ResolveFaceTriangle(
            int faceIndex,
            int[] nextVertex,
            Dictionary<EdgeKey, TriangleEdgeReference> edgeToTriangle)
        {
            if ((uint)faceIndex >= (uint)nextVertex.Length ||
                nextVertex[faceIndex] < 0)
            {
                throw new InvalidOperationException(
                    $"Contour face index {faceIndex} does not refer to a contour edge.");
            }

            EdgeKey key = new(faceIndex, nextVertex[faceIndex]);

            if (!edgeToTriangle.TryGetValue(key, out TriangleEdgeReference result) ||
                result.TriangleIndex < 0)
            {
                throw new InvalidOperationException(
                    $"Contour face {faceIndex} was not found as a unique boundary edge " +
                    "of the triangulated mesh.");
            }

            return result;
        }


        private static void RegisterTriangleEdge(
            Dictionary<EdgeKey, TriangleEdgeReference> map,
            int vertexA,
            int vertexB,
            int triangleIndex,
            int edgeIndex,
            List<NavMeshTriangleConnection> internalConnections)
        {
            EdgeKey key = new(vertexA, vertexB);

            TriangleEdgeReference current =
                new(triangleIndex, edgeIndex);

            // Первое появление ребра.
            if (map.TryAdd(key, current))
                return;

            TriangleEdgeReference previous = map[key];

            // Ребро уже принадлежит двум треугольникам.
            if (previous.TriangleIndex < 0)
            {
                throw new InvalidOperationException(
                    $"Mesh edge ({vertexA}, {vertexB}) belongs to more than two triangles.");
            }

            if (previous.TriangleIndex == triangleIndex)
            {
                throw new InvalidOperationException(
                    $"Triangle {triangleIndex} contains a duplicated edge ({vertexA}, {vertexB}).");
            }

            // Второе появление означает общее внутреннее ребро.
            internalConnections.Add(
                CreateTriangleConnection(previous, current));

            // Помечаем ребро как внутреннее.
            // Оно больше не должно разрешаться как внешняя грань контура.
            map[key] = new TriangleEdgeReference(-1, -1);
        }


        private static NavMeshTriangleConnection CreateTriangleConnection(
            TriangleEdgeReference edgeA,
            TriangleEdgeReference edgeB)
        {
            if (edgeA.TriangleIndex == edgeB.TriangleIndex)
            {
                throw new InvalidOperationException(
                    "A triangle cannot be connected to itself.");
            }

            if (edgeA.TriangleIndex > edgeB.TriangleIndex)
                (edgeA, edgeB) = (edgeB, edgeA);

            return new NavMeshTriangleConnection
            {
                TriangleA = edgeA.TriangleIndex,
                EdgeA = (byte)edgeA.EdgeIndex,

                TriangleB = edgeB.TriangleIndex,
                EdgeB = (byte)edgeB.EdgeIndex
            };
        }


        private static double CrossXZ(Vector3 a, Vector3 b, Vector3 c)
        {
            return ((double)b.X - a.X) * ((double)c.Z - a.Z) -
                   ((double)b.Z - a.Z) * ((double)c.X - a.X);
        }

        private static bool SameXZ(Vector3 a, Vector3 b)
        {
            double dx = (double)a.X - b.X;
            double dz = (double)a.Z - b.Z;

            return dx * dx + dz * dz <=
                   GeometryEpsilon * GeometryEpsilon;
        }

        private static bool PointOnSegmentXZ(
            Vector3 point,
            Vector3 a,
            Vector3 b)
        {
            if (Math.Abs(CrossXZ(a, b, point)) > GeometryEpsilon)
                return false;

            double dot =
                ((double)point.X - a.X) * ((double)point.X - b.X) +
                ((double)point.Z - a.Z) * ((double)point.Z - b.Z);

            return dot <= GeometryEpsilon;
        }

        private static bool SegmentsIntersectXZ(
            Vector3 a,
            Vector3 b,
            Vector3 c,
            Vector3 d)
        {
            double abC = CrossXZ(a, b, c);
            double abD = CrossXZ(a, b, d);
            double cdA = CrossXZ(c, d, a);
            double cdB = CrossXZ(c, d, b);

            if (((abC > GeometryEpsilon && abD < -GeometryEpsilon) ||
                 (abC < -GeometryEpsilon && abD > GeometryEpsilon)) &&
                ((cdA > GeometryEpsilon && cdB < -GeometryEpsilon) ||
                 (cdA < -GeometryEpsilon && cdB > GeometryEpsilon)))
            {
                return true;
            }

            return
                (Math.Abs(abC) <= GeometryEpsilon && PointOnSegmentXZ(c, a, b)) ||
                (Math.Abs(abD) <= GeometryEpsilon && PointOnSegmentXZ(d, a, b)) ||
                (Math.Abs(cdA) <= GeometryEpsilon && PointOnSegmentXZ(a, c, d)) ||
                (Math.Abs(cdB) <= GeometryEpsilon && PointOnSegmentXZ(b, c, d));
        }

        private static T[] Rent<T>(int count)
        {
            return count > 0
                ? ArrayPool<T>.Shared.Rent(count)
                : Array.Empty<T>();
        }

        private readonly struct Bridge
        {
            public readonly int A;
            public readonly int B;

            public Bridge(int a, int b)
            {
                A = a;
                B = b;
            }
        }

        private readonly struct EdgeKey : IEquatable<EdgeKey>
        {
            private readonly int _a;
            private readonly int _b;

            public EdgeKey(int a, int b)
            {
                if (a <= b)
                {
                    _a = a;
                    _b = b;
                }
                else
                {
                    _a = b;
                    _b = a;
                }
            }

            public bool Equals(EdgeKey other)
            {
                return _a == other._a && _b == other._b;
            }

            public override bool Equals(object obj)
            {
                return obj is EdgeKey other && Equals(other);
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(_a, _b);
            }
        }

        private readonly struct TriangleEdgeReference
        {
            public readonly int TriangleIndex;
            public readonly int EdgeIndex;

            public TriangleEdgeReference(int triangleIndex, int edgeIndex)
            {
                TriangleIndex = triangleIndex;
                EdgeIndex = edgeIndex;
            }
        }
    }
}

