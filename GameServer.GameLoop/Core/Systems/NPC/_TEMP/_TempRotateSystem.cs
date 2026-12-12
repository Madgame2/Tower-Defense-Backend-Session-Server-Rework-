using EntityLib.GameRoomExtentions;
using EntityLib.Models;
using GameServer.Domain.SessionWorld;
using GameServer.GameLoop.Core.Simultaion.Steps.Interfaces;
using GameServer.СomponentsForLightweightEntities.Common;
using GameServer.СomponentsForLightweightEntities.NPC_Components;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.GameLoop.Core.Systems.NPC._TEMP
{
    internal class _TempRotateSystem : ITickable
    {
        private Filter _npcFilter;

        private Stash<VelocityComponent> _velocityStash;
        private Stash<RotationComponent> _rotationStash;

        public void OnAwake(GameRoom world)
        {
            _npcFilter = Filter.Create()
                .With<NPCTag>()
                .With<RotationComponent>()
                .With<VelocityComponent>()
                .Build();

            _velocityStash = world.GetStash<VelocityComponent>();
            _rotationStash =world.GetStash<RotationComponent>();
        }

        public async Task Tick(float delta, uint tick, GameRoom world)
        {
            foreach(var npcEnity in world.GetEnities(_npcFilter))
            {
                ref var velocityComponent = ref _velocityStash.Get(npcEnity);
                ref var rotationComponent =ref _rotationStash.Get(npcEnity);

                var velocity = velocityComponent.Velocity;

                // Для наземного NPC учитываем только движение по XZ.
                var direction = new Vector3(velocity.X, 0f, velocity.Z);

                if (direction.LengthSquared() < 0.0001f)
                    continue;

                direction = Vector3.Normalize(direction);

                Matrix4x4 rotationMatrix = Matrix4x4.CreateWorld(Vector3.Zero, -direction, Vector3.UnitY);

                Quaternion rotation = Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(rotationMatrix));

                rotationComponent.Rotation = rotation;
            }
        }
    }
}
