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

                if (velocity.LengthSquared() < 0.0001f)
                    continue;

                var direction = Vector3.Normalize(velocity);
                Vector3 up = Vector3.UnitY;

                Matrix4x4 lookMatrix = Matrix4x4.CreateLookAt(Vector3.Zero, direction, up);
                var rotation = Quaternion.CreateFromRotationMatrix(lookMatrix);

                rotationComponent.Rotation = rotation;
            }
        }
    }
}
