using EntityLib.GameRoomExtentions;
using EntityLib.Models;
using GameServer.Application.Session.Navigation.Agents.Context;
using GameServer.Application.Session.Navigation.Agents.Context.Base;
using GameServer.Domain.Services.Ai.Modules;
using GameServer.Domain.Services.Navigation.Agent.Base;
using GameServer.Domain.SessionWorld;
using GameServer.СomponentsForLightweightEntities.Common;
using GameServer.СomponentsForLightweightEntities.NPC_Components;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Application.NPC.DebugNpc.Ai.Modules
{
    internal class WalkableAiModule : AiStatelesModule
    {
        private Stash<NavAgentComponent<NavAgentContext>> _navAgentStash;
        private Stash<PossitionComponent> _possitionStash;
        private Stash<MoveDirectionComponent> _moveDirectionStash;

        public WalkableAiModule(GameRoom room) : base(room)
        {
            _navAgentStash = room.GetStash<NavAgentComponent<NavAgentContext>>();
            _possitionStash = room.GetStash<PossitionComponent>();
            _moveDirectionStash = room.GetStash<MoveDirectionComponent>();
        }

        public override void Process(float delta, uint objectId)
        {
            var npcEntity = room.ObjectRegistry.Get<Entity, uint>(objectId);

            if (!_navAgentStash.Has(npcEntity) ||
               !_possitionStash.Has(npcEntity))
                return;

            ref var npcNavAgentComponent = ref _navAgentStash.Get(npcEntity);
            ref var possitionComponent = ref _possitionStash.Get(npcEntity);

            ref var context = ref npcNavAgentComponent.Context;

            npcNavAgentComponent.Context.CurrentPosition = possitionComponent.Position;

            ((StatelessNavAgentBase)npcNavAgentComponent.StatelesNavAgent).Update(ref context);

            _moveDirectionStash.Set(npcEntity, new MoveDirectionComponent { Direction = context.DesiredDirection });
        }
    }
}
