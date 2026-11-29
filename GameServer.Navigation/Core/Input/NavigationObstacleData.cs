using GameServer.Navigation.Core.Geometry.HitBox;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.Core.Input
{
    public readonly struct NavigationObstacleData
    {
        public readonly Vector3 Possition;
        public readonly Quaternion Rotation;
        public readonly HitBoxData HitBox;

        public NavigationObstacleData(
    Vector3 possition,
    Quaternion rotation,
    HitBoxData hitBox)
        {
            Possition = possition;
            Rotation = rotation;
            HitBox = hitBox;
        }
    }
}
