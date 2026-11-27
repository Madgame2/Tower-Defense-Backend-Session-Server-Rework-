using GameServer.Domain.SessionWorld.Interfaces.ReplicationService.Models.Gameplay.Payload.Projectile.Meta;
using GameServer.Domain.SessionWorld.Interfaces.ReplicationService.Models.Gameplay.Payload.Projectile.Payload;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace GameServer.Domain.SessionWorld.Interfaces.ReplicationService.Models.Gameplay.Payload.Projectile
{
    [StructLayout(LayoutKind.Explicit)]
    public struct ProjectileEventPayload
    {

        [FieldOffset(0)]
        public ProjectileEventType EventType;

        [FieldOffset(1)]
        public HitPayload HitPayload;
        public int GetSize()
        {
            return 1 + EventType switch
            {
                ProjectileEventType.Hit => HitPayload.GetSize(),
                _ => throw new ArgumentOutOfRangeException(nameof(EventType))
            };
        }

        internal int WriteTo(Span<byte> destination)
        {
            int size = GetSize();

            if (destination.Length < size)
                throw new ArgumentException("Destination buffer is too small.");

            destination[0] = (byte)EventType;

            int written = EventType switch
            {
                ProjectileEventType.Hit =>
                    HitPayload.WriteTo(destination.Slice(1)),

                _ => throw new ArgumentOutOfRangeException(nameof(EventType))
            };

            return 1 + written;
        }
    }
}
