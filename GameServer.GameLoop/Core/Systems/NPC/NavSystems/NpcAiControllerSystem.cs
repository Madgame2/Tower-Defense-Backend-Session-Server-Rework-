using EntityLib.GameRoomExtentions;
using EntityLib.Models;
using GameServer.Domain.SessionWorld;
using GameServer.GameLoop.Core.Simultaion.Steps.Interfaces;
using GameServer.СomponentsForLightweightEntities.Common;
using GameServer.СomponentsForLightweightEntities.NPC_Components;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.GameLoop.Core.Systems.NPC.NavSystems
{
    internal class NpcAiControllerSystem : ITickable
    {
        private Filter _npcFilter;

        private Stash<NpcAiControllerComponent> _aiStash;
        private Stash<IDComponent> _idStash;
        public void OnAwake(GameRoom world)
        {
            _npcFilter = Filter.Create()
                .With<NPCTag>()
                .With<IDComponent>()
                .With<NpcAiControllerComponent>()
                .Build();

            _idStash = world.GetStash<IDComponent>();
            _aiStash = world.GetStash<NpcAiControllerComponent>();
        }

        public async Task Tick(float delta, uint tick, GameRoom world)
        {
            List<Task> tasks = new();

            foreach (var npcEntity in world.GetEnities(_npcFilter))
            {
                ref var npcAiControllerComponent = ref _aiStash.Get(npcEntity);
                ref var idComponent = ref _idStash.Get(npcEntity);

                var aiController = npcAiControllerComponent.AiController;
                uint objectId = idComponent.ObjectId;

                tasks.Add(aiController.Tick(delta, objectId));
            }

            await Task.WhenAll(tasks);
        }
    }
}
