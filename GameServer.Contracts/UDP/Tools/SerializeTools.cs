using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Contracts.UDP.Tools
{
    public static class SerializeTools
    {

        public static void WriteUInt32(Span<byte> buffer, ref int offset, uint value)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(buffer.Slice(offset), value);
            offset += sizeof(uint);
        }

        public static void WriteSingle(Span<byte> buffer, ref int offset, float value)
        {
            BinaryPrimitives.WriteSingleLittleEndian(buffer.Slice(offset), value);
            offset += sizeof(float);
        }

        public static void WriteVector3(Span<byte> buffer, ref int offset, Vector3 v)
        {
            WriteSingle(buffer, ref offset, v.X);
            WriteSingle(buffer, ref offset, v.Y);
            WriteSingle(buffer, ref offset, v.Z);
        }

        public static void WriteQuaternion(Span<byte> buffer, ref int offset, Quaternion q)
        {
            WriteSingle(buffer, ref offset, q.X);
            WriteSingle(buffer, ref offset, q.Y);
            WriteSingle(buffer, ref offset, q.Z);
            WriteSingle(buffer, ref offset, q.W);
        }
    }
}

