using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Domain.SessionWorld.Interfaces.ReplicationService.Models.Gameplay.Payload.Projectile.Payload
{
    public struct HitPayload
    {
        public uint TargetId;

        public int GetSize()
        {
            return 4;
        }

        public int WriteTo(Span<byte> destination)
        {
            if (destination.Length < GetSize())
                throw new ArgumentException("Destination buffer is too small.");

            BinaryPrimitives.WriteUInt32LittleEndian(
                destination.Slice(0, 4),
                TargetId);

            return GetSize();
        }
    }
}
