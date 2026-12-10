using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using GameServer.Contracts.UDP.Tools;

namespace GameServer.Contracts.WorldStates.EntityState.Npc
{
    public struct NpcState
    {
        private const int PACKET_SIZE = sizeof(uint) + sizeof(float) * 3 + sizeof(float) * 4 + sizeof(float) * 3 + sizeof(float);

        public uint ObjectId;
        public Vector3 Possition;
        public Quaternion Rotation;
        public Vector3 Velocity;
        public float CurentHp;


        internal int GetSize() => PACKET_SIZE;

        internal int WriteTo(Span<byte> span)
        {
            int offset = 0;

            SerializeTools.WriteUInt32(span, ref offset, ObjectId);
            SerializeTools.WriteVector3(span, ref offset, Possition);
            SerializeTools.WriteQuaternion(span, ref offset, Rotation);
            SerializeTools.WriteVector3(span, ref offset, Velocity);
            SerializeTools.WriteSingle(span, ref offset, CurentHp);

            return offset;
        }
    }
}
