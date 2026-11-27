using GameServer.Domain.NPC.Meta;
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Drawing;
using System.Numerics;
using System.Text;

namespace GameServer.Domain.SessionWorld.Interfaces.ReplicationService.Models.Spawn.Payload.NPC
{
    public struct NpcPayload
    {
        public Vector3 Position;
        public Quaternion Rotation;
        public float HP;
        public ushort PrefabID;
        public NpcType RelationshipType;

        public const int Size =
            3 * 4 +     // Vector3
            4 * 4 +     //Quaternion
            4 +         //HP
            2 +         //PreafabId
            1;          //NpcType
            


        public int WriteTo(Span<byte> destination)
        {
            if (destination.Length < Size)
                throw new ArgumentException("Destination buffer is too small.");

            int offset = 0;

            WriteVector3(destination, ref offset, Position);
            WriteQuaternion(destination, ref offset, Rotation);
            WriteFloat(destination, ref offset, HP);
            WriteUShort(destination, ref offset, PrefabID);

            destination[offset++] = (byte)RelationshipType;

            return offset;
        }

        private static void WriteUShort(Span<byte> destination, ref int offset, ushort value)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(
                destination.Slice(offset, 2), value);

            offset += 2;
        }

        private static void WriteVector3(
            Span<byte> destination,
            ref int offset,
            Vector3 value)
        {
            WriteFloat(destination, ref offset, value.X);
            WriteFloat(destination, ref offset, value.Y);
            WriteFloat(destination, ref offset, value.Z);
        }

        private static void WriteQuaternion(
            Span<byte> destination,
            ref int offset,
            Quaternion value)
        {
            WriteFloat(destination, ref offset, value.X);
            WriteFloat(destination, ref offset, value.Y);
            WriteFloat(destination, ref offset, value.Z);
            WriteFloat(destination, ref offset, value.W);
        }

        private static void WriteFloat(
            Span<byte> destination,
            ref int offset,
            float value)
        {
            BinaryPrimitives.WriteInt32LittleEndian(
                destination.Slice(offset, 4),
                BitConverter.SingleToInt32Bits(value));

            offset += 4;
        }
    }
}
