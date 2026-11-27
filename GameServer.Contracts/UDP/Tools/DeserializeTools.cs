using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Contracts.UDP.Tools
{
    public static class DeserializeTools
    {

        // ---- Read helpers ----

        public static uint ReadUInt32(ReadOnlySpan<byte> buffer, ref int offset)
        {
            var value = BinaryPrimitives.ReadUInt32LittleEndian(buffer.Slice(offset));
            offset += sizeof(uint);
            return value;
        }

        public static float ReadSingle(ReadOnlySpan<byte> buffer, ref int offset)
        {
            var value = BinaryPrimitives.ReadSingleLittleEndian(buffer.Slice(offset));
            offset += sizeof(float);
            return value;
        }

        public static Vector3 ReadVector3(ReadOnlySpan<byte> buffer, ref int offset) =>
            new(ReadSingle(buffer, ref offset),
                ReadSingle(buffer, ref offset),
                ReadSingle(buffer, ref offset));

        public static Quaternion ReadQuaternion(ReadOnlySpan<byte> buffer, ref int offset) =>
            new(ReadSingle(buffer, ref offset),
                ReadSingle(buffer, ref offset),
                ReadSingle(buffer, ref offset),
                ReadSingle(buffer, ref offset));
    }
}
