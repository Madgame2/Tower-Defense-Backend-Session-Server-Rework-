using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Domain.SessionWorld.Interfaces.ReplicationService.Models.Gameplay.Payload.Projectile.Payload
{
    public struct HitPayload
    {
        public uint TargetId;
        public Vector3 WorldHitPoint;
        public Quaternion Rotation;

        public int GetSize()
        {
            return 4 + sizeof(float)*3 + sizeof(float)*4;
        }

        public int WriteTo(Span<byte> destination)
        {
            if (destination.Length < GetSize())
                throw new ArgumentException("Destination buffer is too small.");

            BinaryPrimitives.WriteUInt32LittleEndian(
                destination.Slice(0, 4),
                TargetId);

            BinaryPrimitives.WriteSingleLittleEndian(destination.Slice(4, 4), WorldHitPoint.X);
            BinaryPrimitives.WriteSingleLittleEndian(destination.Slice(8, 4), WorldHitPoint.Y);
            BinaryPrimitives.WriteSingleLittleEndian(destination.Slice(12, 4), WorldHitPoint.Z);

            BinaryPrimitives.WriteSingleLittleEndian(destination.Slice(16, 4), Rotation.X);
            BinaryPrimitives.WriteSingleLittleEndian(destination.Slice(20, 4), Rotation.Y);
            BinaryPrimitives.WriteSingleLittleEndian(destination.Slice(24, 4), Rotation.Z);
            BinaryPrimitives.WriteSingleLittleEndian(destination.Slice(28, 4), Rotation.W);

            return GetSize();
        }
    }
}
