using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.NavigationMesh.Indexes.Model
{
    internal readonly struct BvhNode
    {
        // Ограничивающий прямоугольник в плоскости XZ.
        public readonly float MinX;
        public readonly float MinZ;

        public readonly float MaxX;
        public readonly float MaxZ;

        // Дочерние узлы.
        // Для листа равны -1.
        public readonly int LeftChild;
        public readonly int RightChild;

        // Диапазон треугольников в TriangleSpatialIndex.
        // Используется только для листьев.
        public readonly int FirstTriangle;
        public readonly int TriangleCount;

        public bool IsLeaf => TriangleCount > 0;

        public BvhNode(
            float minX,
            float minZ,
            float maxX,
            float maxZ,
            int leftChild,
            int rightChild,
            int firstTriangle,
            int triangleCount)
        {
            MinX = minX;
            MinZ = minZ;

            MaxX = maxX;
            MaxZ = maxZ;

            LeftChild = leftChild;
            RightChild = rightChild;

            FirstTriangle = firstTriangle;
            TriangleCount = triangleCount;
        }

        public bool Contains(Vector2 position, float epsilon = 0f)
        {
            return
                position.X >= MinX - epsilon &&
                position.X <= MaxX + epsilon &&
                position.Y >= MinZ - epsilon &&
                position.Y <= MaxZ + epsilon;
        }
    }
}
