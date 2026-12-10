using GameServer.Domain.SessionWorld.Interfaces.ReplicationService.Models.Meta;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using GameServer.Contracts.WorldStates.EntityState.Projectile;
using System.Numerics;
using GameServer.Contracts.WorldStates.EntityState.Npc;

namespace GameServer.Contracts.WorldStates.EntityState
{
    [StructLayout(LayoutKind.Explicit)]
    public struct EntityState
    {
        [FieldOffset(0)]
        public ObjectType objectType;

        [FieldOffset(1)]
        public ProjectileState projectile;

        [FieldOffset(1)]
        public NpcState Npc;

        public readonly int GetSize()
        {
            return 1 + (objectType switch
            {
                ObjectType.Projectile => projectile.GetSize(),
                ObjectType.Npc => Npc.GetSize(),
                _ => throw new NotSupportedException(
                    $"Unsupported entity type: {objectType}")
            });
        }

        public readonly int WriteTo(Span<byte> destination)
        {
            destination[0] = (byte)objectType;

            return 1 + (objectType switch
            {
                ObjectType.Projectile => projectile.WriteTo(destination.Slice(1)),
                ObjectType.Npc => Npc.WriteTo(destination.Slice(1)),

                _ => throw new NotSupportedException(
                    $"Unsupported entity type: {objectType}")
            });
        }

        public static EntityState ProjectileSnapshot(
            uint objectID,
            Vector3 position,
            Quaternion rotation)
        {
            return new EntityState
            {
                objectType = ObjectType.Projectile,
                projectile = new ProjectileState
                {
                    ObjectId = objectID,
                    Position = position,
                    Rotation = rotation
                }
            };
        }


        public static EntityState NpcSnapshot(
            uint objectID,
            Vector3 position,
            Quaternion rotation,
            Vector3 velocity)
        {
            return new EntityState
            {
                objectType = ObjectType.Npc,
                Npc = new NpcState
                {
                    ObjectId = objectID,
                    Possition = position,
                    Rotation = rotation,
                    Velocity = velocity,
                    CurentHp = -1
                }
            };
        }

        public static EntityState NpcSnapshot(
            uint objectID,
            Vector3 position,
            Quaternion rotation,
            Vector3 velocity,
            float currentHp)
        {
            return new EntityState
            {
                objectType = ObjectType.Npc,
                Npc = new NpcState
                {
                    ObjectId = objectID,
                    Possition = position,
                    Rotation = rotation,
                    Velocity = velocity,
                    CurentHp = currentHp
                }
            };
        }
    }
}
