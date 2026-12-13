using EntityLib.GameRoomExtentions;
using EntityLib.Models;
using GameServer.Domain.ObjectController.Stateless.Interactions;
using GameServer.Domain.Services.EventQueue.DTO;
using GameServer.Domain.Services.EventQueue.DTO.Meta;
using GameServer.Domain.Services.EventQueue.interfaces;
using GameServer.Domain.SessionWorld;
using GameServer.Domain.SessionWorld.Interfaces.ReplicationService.Models;
using GameServer.Domain.SessionWorld.Interfaces.ReplicationService.Models.Gameplay.Payload;
using GameServer.Domain.SessionWorld.Interfaces.ReplicationService.Models.Gameplay.Payload.Projectile;
using GameServer.Domain.SessionWorld.Interfaces.ReplicationService.Models.Gameplay.Payload.Projectile.Meta;
using GameServer.Domain.SessionWorld.Interfaces.ReplicationService.Models.Gameplay.Payload.Projectile.Payload;
using GameServer.Domain.SessionWorld.Interfaces.ReplicationService.Models.Meta;
using GameServer.GameLoop.Core.Simultaion.Steps.Interfaces;
using GameServer.СomponentsForLightweightEntities.Common;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.GameLoop.Core.Systems.Projectiles
{
    internal class HitEventsDequeue : ITickable
    {
        private GameRoom _gameRoom;
        private ILogger<HitEventsDequeue> _logger;
        private IEventQueue<HitObjectEvent> _hitEventsQueue;
        private HitObjectEvent[] _eventBuffer = new HitObjectEvent[128];

        private Stash<ObjectControllerComponent> _controllerStash;

        public HitEventsDequeue(ILogger<HitEventsDequeue> logger)
        {
            _logger = logger;
        }

        public void OnAwake(GameRoom world)
        {
            _gameRoom = world;
            _hitEventsQueue = world.EventsRegester.GetQueue<HitObjectEvent>();

            _controllerStash = world.GetStash<ObjectControllerComponent>();
        }

        public async Task Tick(float delta, uint tick, GameRoom world)
        {
            var eventsCount = _hitEventsQueue.Drain(_eventBuffer);

            for (int i = 0; i < eventsCount; i++)
            {
                ref readonly var hitEvent = ref _eventBuffer[i];

                var targetType = hitEvent.TargetType;

                switch (targetType)
                {

                    case HitTargetType.Entity:
                        SendHitEvevent(tick,hitEvent.ProjectileId, hitEvent.TargetId,hitEvent.Point, hitEvent.Rotaion);
                        ProcessDamageToEntity(hitEvent.TargetId, hitEvent.Damage);
                        DeleteProjectile(hitEvent.ProjectileId);
                        break;

                    case HitTargetType.GameObject:

                        DeleteProjectile(hitEvent.ProjectileId);
                        break;

                    case HitTargetType.Static:
                        SendHitEvevent(tick, hitEvent.ProjectileId, hitEvent.TargetId, hitEvent.Point, hitEvent.Rotaion);
                        DeleteProjectile(hitEvent.ProjectileId);
                        break;
                }
            }
        }

        private void SendHitEvevent(uint tick, uint projectileId, uint targetId, Vector3 hitPoint, Quaternion rotation)
        {
            var hitPayload = new HitPayload
            {
                TargetId = targetId,
                WorldHitPoint = hitPoint,
                Rotation = rotation,
            };

            var projectiPayload = new ProjectileEventPayload
            {
                EventType = ProjectileEventType.Hit,
                HitPayload = hitPayload
            };

            var payload = new GameplayeEventPayload
            {
                ProjectilePayload = projectiPayload
            };

            var serverEvent = ServerEvent.GamePlay(projectileId, ObjectType.Projectile, payload);

            _gameRoom.EnqueuEvent(tick, serverEvent);
        }

        private void ProcessDamageToEntity(uint targetId, float damage)
        {
            var targetEntity = _gameRoom.ObjectRegistry.Get<Entity, uint>(targetId);

            ref var controllerComponent = ref _controllerStash.Get(targetEntity);

            var controller = controllerComponent.ObjectController;

            if (controller is IAttackableStatless<Entity> statelsAttackable)
            {
                statelsAttackable.TakeDamage(targetEntity, damage);
            }
        }

        private void DeleteProjectile(uint projectileId)
        {
            var deletedEntity = _gameRoom.ObjectRegistry.RemoveBy<Entity, uint>(projectileId);

            _gameRoom.DeleteEntity(deletedEntity);
        }
    }
}