using EntityLib.GameRoomExtentions;
using EntityLib.Models;
using GameServer.Domain.Behaviors.Stateless;
using GameServer.Domain.ObjectController.Stateless.Interactions;
using GameServer.Domain.SessionWorld;
using GameServer.СomponentsForLightweightEntities.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.GameDefinitions.NPC.DebugNPC.Controller
{
    public class DebugNPCController : StatelessObjectController<Entity>, IAttackableStatless<Entity>, IDeathableStatless<Entity>
    {
        private Stash<HPComponent> _hpStash;

        public DebugNPCController(GameRoom linkedRoom) : base(linkedRoom)
        {
            _hpStash = _linkedRoom.GetStash<HPComponent>();
        }

        public void DestroyEntity(Entity entity)
        {
            _linkedRoom.ObjectRegistry.Remove(entity);

            _linkedRoom.DeleteEntity(entity);
        }

        public void TakeDamage(Entity targetEntity, float damage)
        {
            if (!_hpStash.Has(targetEntity))
                return;

            ref var hp = ref _hpStash.Get(targetEntity);

            hp.HP = Math.Max(0, hp.HP - damage);
        }
    }
}
