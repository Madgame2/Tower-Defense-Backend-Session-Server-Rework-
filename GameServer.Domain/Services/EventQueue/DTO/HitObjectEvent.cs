using GameServer.Domain.Services.EventQueue.DTO.Meta;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using static System.Net.Mime.MediaTypeNames;

namespace GameServer.Domain.Services.EventQueue.DTO
{
    public struct HitObjectEvent
    {
        public HitTargetType TargetType;

        public uint ProjectileId;
        public uint TargetId;

        public Vector3 Point;
        public Vector3 Normal;

        public float Damage;

        public static HitObjectEvent Entity(uint projectileID, uint targetID, float damage, Vector3 point, Vector3 normal)
        {
            return new HitObjectEvent
            {
                TargetType = HitTargetType.Entity,

                ProjectileId = projectileID,
                TargetId = targetID,

                Damage = damage,

                Point = point,
                Normal = normal
            };
        }

        public static HitObjectEvent GameObject(uint projectileID, uint targetID, float damage, Vector3 point, Vector3 normal)
        {
            return new HitObjectEvent
            {
                TargetType = HitTargetType.GameObject,

                ProjectileId = projectileID,
                TargetId = targetID,

                Damage = damage,

                Point = point,
                Normal = normal
            };
        }

        public static HitObjectEvent Static(uint objectId, Vector3 point, Vector3 normal)
        {
            return new HitObjectEvent
            {
                TargetType = HitTargetType.Static,

                ProjectileId = objectId,

                Point = point,
                Normal = normal
            };
        }
    }
}
