using EntityLib.GameRoomExtentions;
using EntityLib.Models;
using GameServer.Application.Components.GameObjectsComponents.HitBoxes.Meta;
using GameServer.Application.Services.LightEnityesSpawnerService.Extentions;
using GameServer.Domain.Behaviors.Stateless;
using GameServer.Domain.NPC.Factory;
using GameServer.Domain.NPC.Meta;
using GameServer.Domain.SessionWorld;
using GameServer.Domain.SessionWorld.Interfaces.LightEntitiesSpawnService;
using GameServer.Domain.SessionWorld.Interfaces.ReplicationService.Models.Meta;
using GameServer.GameDefinitions.NPC.DebugNPC.Controller;
using GameServer.GameLoop.Core.Simultaion.Steps.Interfaces;
using GameServer.СomponentsForLightweightEntities.Common;
using GameServer.СomponentsForLightweightEntities.Network;
using GameServer.СomponentsForLightweightEntities.NPC_Components;
using GameServer.СomponentsForLightweightEntities.Projectile_components;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;

namespace GameServer.GameLoop.Core.Systems.NPC._TEMP
{
    internal class _TempNPCSpawnSystem : ITickable
    {
        private Stash<NPCTag> _npcStash;

        private StatelessObjectController<Entity> _controller;



        public void OnAwake(GameRoom world)
        {
            _npcStash = world.GetStash<NPCTag>();

            _controller = new DebugNPCController(world);
        }

        public async Task Tick(float delta, uint tick, GameRoom world)
        {
            var enitiesCount = _npcStash.Size;

            if (enitiesCount > 0)
                return;

            await SpawnNPC(world);
        }

        private async Task SpawnNPC(GameRoom world)
        {
            var cpreatedNpc = await ((INpcFactory<Entity>)world.NpcFactory).CreateDebugNpcAsync();

            world.ObjectRegistry.Add(cpreatedNpc);
        }
    }
}
