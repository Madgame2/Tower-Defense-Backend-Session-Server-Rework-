using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Core.Tiles.Links.Models
{
    public readonly struct NavTileBoundarySegment
    {
        // Существующее представление общей границы.
        // Высота остаётся усреднённой, как и раньше.
        public NavTileBoundaryPoint Start { get; }
        public NavTileBoundaryPoint End { get; }

        // Исходная геометрия первого NavTile.
        public NavTileBoundaryPoint FirstTileStart { get; }
        public NavTileBoundaryPoint FirstTileEnd { get; }

        // Исходная геометрия второго NavTile.
        public NavTileBoundaryPoint SecondTileStart { get; }
        public NavTileBoundaryPoint SecondTileEnd { get; }

        // Старый конструктор сохраняем.
        public NavTileBoundarySegment(
            NavTileBoundaryPoint start,
            NavTileBoundaryPoint end)
            : this(start, end, start, end, start, end)
        {
        }

        public NavTileBoundarySegment(
            NavTileBoundaryPoint start,
            NavTileBoundaryPoint end,
            NavTileBoundaryPoint firstTileStart,
            NavTileBoundaryPoint firstTileEnd,
            NavTileBoundaryPoint secondTileStart,
            NavTileBoundaryPoint secondTileEnd)
        {
            Start = start;
            End = end;

            FirstTileStart = firstTileStart;
            FirstTileEnd = firstTileEnd;

            SecondTileStart = secondTileStart;
            SecondTileEnd = secondTileEnd;
        }
    }
}
