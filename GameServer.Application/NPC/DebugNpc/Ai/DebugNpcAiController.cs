using EntityLib.GameRoomExtentions;
using EntityLib.Models;
using GameServer.Domain.Services.Ai;
using GameServer.Domain.SessionWorld;
using GameServer.Domain.SessionWorld.Interfaces.ObjectRegester;
using GameServer.СomponentsForLightweightEntities.NPC_Components;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Application.NPC.DebugNpc.Ai
{
    internal class DebugNpcAiController : StatelessAIController
    {
        private Stash<AiModulesComponent> _aiModulesStash;

        public DebugNpcAiController(GameRoom room) : base(room) {

            _aiModulesStash = room.GetStash<AiModulesComponent>();
        }

        public override async Task Tick(float delta, uint objectId)
        {
            var entity = LinkedRoom.ObjectRegistry.Get<Entity, uint>(objectId);

            if (!_aiModulesStash.Has(entity))
                return;

            ref var aiModulesComponent = ref _aiModulesStash.Get(entity);

            foreach (var module in aiModulesComponent.Modules)
            {
                module.Process(delta, objectId);
            }
        }
    }
}
