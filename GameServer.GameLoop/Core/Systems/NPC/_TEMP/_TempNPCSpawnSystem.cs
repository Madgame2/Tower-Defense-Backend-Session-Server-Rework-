using EntityLib.GameRoomExtentions;
using EntityLib.Models;
using GameServer.Application.Components.GameObjectsComponents.HitBoxes.Meta;
using GameServer.Application.Services.LightEnityesSpawnerService.Extentions;
using GameServer.Domain.Behaviors.Stateless;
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
        private ILightEntitySpawner<Entity> _lightEnitySpawner;

        private Stash<NPCTag> _npcStash;

        private StatelessObjectController<Entity> _controller;

        public _TempNPCSpawnSystem(ILightEntitySpawner<Entity> entitySpawner)
        {
            _lightEnitySpawner = entitySpawner;
        }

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
            var npcPossition_y = await world.worldQueryService.GetHeightAt(-5, -5);
            var npcPossition = new Vector3(-5, npcPossition_y, -5);


            var hitBoxdata = new HitboxData
            {
                ShapeType = Application.Components.GameObjectsComponents.HitBoxes.Meta.Enums.HitboxShapeType.Capsule
            };
            hitBoxdata.Shape.Capsule = new Application.Components.GameObjectsComponents.HitBoxes.Meta.Model.CapsuleHitboxData();
            hitBoxdata.Shape.Capsule.Radius = 0.5f;
            hitBoxdata.Shape.Capsule.Height = 3f;
            hitBoxdata.Shape.Capsule.Center = new Vector3(0, 1.5f, 0);

            var NPC = _lightEnitySpawner.CreateEntity()
                .With<NPCTag>()
                .With<NetworkLinkedTag>()
                .With<HittableTag>()
                .With(new HPComponent { HP = 100})
                .With(new ObjectControllerComponent { ObjectController = _controller})
                .With(new LightHitBoxComponent { Data = hitBoxdata })
                .With(new ObjectTypeComponent { ObjectType = ObjectType.Npc})
                .With(new RelationshipTypeComponent { BehaviorType = NpcType.Aggressive})
                .With(new PossitionComponent { Position= npcPossition })
                .With<RotationComponent>()
                .Build();

            world.ObjectRegistry.Add(NPC);
        }
    }
}
