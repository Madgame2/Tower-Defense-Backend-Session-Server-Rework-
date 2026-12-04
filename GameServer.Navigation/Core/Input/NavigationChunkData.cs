using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.Core.Input
{
    public struct NavigationChunkData
    {
        public int ChunkX { get; }
        public int ChunkZ { get; }

        public int Size { get; }

        public ReadOnlyMemory<float> HeightMap { get; }
        public ReadOnlyMemory<byte> AreaMap { get; }
        public ReadOnlyMemory<NavigationObstacleData> Obstacles { get; }
        public Vector2 Pivot { get; internal set; }

        public NavigationChunkData(
            int chunkX,
            int chunkZ,
            int size,
            Vector2 pivot,
            ReadOnlyMemory<float> heightMap,
            ReadOnlyMemory<byte> areaMap,
            ReadOnlyMemory<NavigationObstacleData> obstacles)
        {
            ChunkX = chunkX;
            ChunkZ = chunkZ;
            Size = size;
            Pivot = pivot;
            HeightMap = heightMap;
            AreaMap = areaMap;
            Obstacles = obstacles;
        }
    }
}
