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

namespace GameServer.GameLoop.Core.Systems.NPC.NavSystems
{
    public class NpcMovmentSystem : ITickable
    {
        private ILogger<NpcMovmentSystem> _logger;
        private const float TMEP_NPC_SPEED = 1f;

        private Filter _npcFilter;

        private Stash<MoveDirectionComponent> _directionStash;
        private Stash<PossitionComponent> _positionStash;

        public NpcMovmentSystem(ILogger<NpcMovmentSystem> logger)
        {
            _logger = logger;
        }

        public void OnAwake(GameRoom world)
        {
            _npcFilter = Filter.Create()
                .With<NPCTag>()
                .With<MoveDirectionComponent>()
                .With<PossitionComponent>()
                .Build();

            _directionStash = world.GetStash<MoveDirectionComponent>();
            _positionStash = world.GetStash<PossitionComponent>();
        }

        public async Task Tick(float delta, uint tick, GameRoom world)
        {
            foreach (var npc in world.GetEnities(_npcFilter))
            {
                ref var positionComponent = ref _positionStash.Get(npc);
                ref var directionComponent = ref _directionStash.Get(npc);

                positionComponent.Position += directionComponent.Direction * TMEP_NPC_SPEED * delta;
            }
        }
    }
}
