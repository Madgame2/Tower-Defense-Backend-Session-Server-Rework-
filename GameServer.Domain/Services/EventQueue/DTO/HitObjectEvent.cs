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
        public Quaternion Rotaion;

        public float Damage;

        public static HitObjectEvent Entity(uint projectileID, uint targetID, float damage, Vector3 point, Quaternion rotation)
        {
            return new HitObjectEvent
            {
                TargetType = HitTargetType.Entity,

                ProjectileId = projectileID,
                TargetId = targetID,

                Damage = damage,

                Point = point,
                Rotaion = rotation
            };
        }

        public static HitObjectEvent GameObject(uint projectileID, uint targetID, float damage, Vector3 point, Quaternion rotation)
        {
            return new HitObjectEvent
            {
                TargetType = HitTargetType.GameObject,

                ProjectileId = projectileID,
                TargetId = targetID,

                Damage = damage,

                Point = point,
                Rotaion = rotation
            };
        }

        public static HitObjectEvent Static(uint objectId, Vector3 point, Quaternion rotation)
        {
            return new HitObjectEvent
            {
                TargetType = HitTargetType.Static,

                ProjectileId = objectId,

                Point = point,
                Rotaion = rotation
            };
        }
    }
}
