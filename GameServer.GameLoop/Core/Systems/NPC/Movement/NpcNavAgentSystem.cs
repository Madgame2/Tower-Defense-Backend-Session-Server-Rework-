using EntityLib.GameRoomExtentions;
using EntityLib.Models;
using GameServer.Domain.SessionWorld;
using GameServer.GameLoop.Core.Simultaion.Steps.Interfaces;
using GameServer.СomponentsForLightweightEntities.Common;
using GameServer.СomponentsForLightweightEntities.NPC_Components;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.GameLoop.Core.Systems.NPC.Movement
{
    public class NpcNavAgentSystem : ITickable
    {
        private ILogger<NpcNavAgentSystem> _logger;
        private const float TMEP_NPC_SPEED = 1f;

        private Filter _npcFilter;

        private Stash<MoveDirectionComponent> _directionStash;
        private Stash<VelocityComponent> _velocityStash;

        public NpcNavAgentSystem(ILogger<NpcNavAgentSystem> logger)
        {
            _logger = logger;
        }

        public void OnAwake(GameRoom world)
        {
            _npcFilter = Filter.Create()
                .With<NPCTag>()
                .With<MoveDirectionComponent>()
                .Build();

            _directionStash = world.GetStash<MoveDirectionComponent>();
            _velocityStash = world.GetStash<VelocityComponent>();
        }

        public async Task Tick(float delta, uint tick, GameRoom world)
        {
            foreach (var npc in world.GetEnities(_npcFilter))
            {
                ref var directionComponent = ref _directionStash.Get(npc);

                var newVelocity = directionComponent.Direction * TMEP_NPC_SPEED;

                _velocityStash.Set(npc, new VelocityComponent { Velocity = newVelocity });
            }
        }
    }
}
