using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.Core.Geometry.HitBox.Models
{
    public struct CapsuleHitBox
    {
        public Vector3 Center;
        public Quaternion Rotation;

        public float Radius;
        public float Height;
    }
}
