using EntityLib.GameRoomExtentions;
using EntityLib.Models;
using GameServer.Domain.SessionWorld;
using GameServer.GameLoop.Core.Simultaion.Steps.Interfaces;
using GameServer.СomponentsForLightweightEntities.Common;
using GameServer.СomponentsForLightweightEntities.NPC_Components;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.GameLoop.Core.Systems.NPC.Movement
{
    internal class NpcVelocityApplySystem : ITickable
    {
        private Filter _npcFilter;

        private Stash<VelocityComponent> _velocityStash;
        private Stash<PossitionComponent> _positionStash;

        public void OnAwake(GameRoom world)
        {
            _npcFilter = Filter.Create()
                .With<NPCTag>()
                .With<VelocityComponent>()
                .With<PossitionComponent>()
                .Build();

            _velocityStash = world.GetStash<VelocityComponent>();
            _positionStash = world.GetStash<PossitionComponent>();
        }

        public async Task Tick(float delta, uint tick, GameRoom world)
        {
            foreach(var npcEntity in world.GetEnities(_npcFilter))
            {
                ref var possitionComponent = ref _positionStash.Get(npcEntity);
                ref var velocityComponent = ref _velocityStash.Get(npcEntity);

                possitionComponent.Position += velocityComponent.Velocity * delta;
            }
        }
    }
}
