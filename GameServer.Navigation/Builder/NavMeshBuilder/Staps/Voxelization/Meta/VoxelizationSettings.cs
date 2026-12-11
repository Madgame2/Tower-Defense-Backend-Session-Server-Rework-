using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.Voxelization.Meta
{
    public readonly struct VoxelizationSettings
    {
        public readonly float CellSize;
        public readonly float CellHeight;

        public VoxelizationSettings(
            float cellSize,
            float cellHeight)
        {
            CellSize = cellSize;
            CellHeight = cellHeight;
        }
    }
}
