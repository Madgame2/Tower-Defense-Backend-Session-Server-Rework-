using GameServer.Navigation.Core.Tiles.Meta;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.Core.Tools.PortalBuilder.Models
{
    public readonly struct BoundaryEndpoint
    {
        public NavTileDirection Direction { get; }
        public Vector3 Position { get; }
        public int EdgeIndex { get; }

        public float AlongCoordinate { get; }

        public BoundaryEndpoint(NavTileDirection direction, Vector3 position, int edgeIndex)
        {
            Direction = direction;
            Position = position;
            EdgeIndex = edgeIndex;
            AlongCoordinate = GetAlongCoordinate(direction, position);
        }

        private static float GetAlongCoordinate(NavTileDirection direction, Vector3 position)
        {
            return direction switch
            {
                NavTileDirection.North => position.X,
                NavTileDirection.South => position.X,
                NavTileDirection.East => position.Z,
                NavTileDirection.West => position.Z,
                _ => throw new ArgumentOutOfRangeException(nameof(direction))
            };
        }

    }
}
