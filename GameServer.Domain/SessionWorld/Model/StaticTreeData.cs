using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Domain.SessionWorld.Model
{
    public struct StaticTreeData
    {
        public Vector2 LocalPosition;
        public Quaternion Rotation = Quaternion.Identity;
        public float Scale = 1.0f;

        public StaticTreeData()
        {

        }
    }
}
