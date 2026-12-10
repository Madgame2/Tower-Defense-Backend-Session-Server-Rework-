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

        public int GetSize()
        {
            return 4 + sizeof(float)*3;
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

            return GetSize();
        }
    }
}
