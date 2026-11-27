using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Domain.Services.HitBoxColission.Model
{
    public struct HitResult
    {
        public Vector3 Direction;
        public Vector3 Point;
        public float Depth;
    }
}
