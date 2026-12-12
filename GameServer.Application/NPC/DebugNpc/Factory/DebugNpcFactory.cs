using EntityLib.Models;
using GameServer.Application.Components.GameObjectsComponents.HitBoxes.Meta;
using GameServer.Application.NPC.DebugNpc.Ai;
using GameServer.Application.NPC.DebugNpc.Ai.Modules;
using GameServer.Application.Services.LightEnityesSpawner;
using GameServer.Application.Services.LightEnityesSpawnerService.Extentions;
using GameServer.Application.Session.Navigation.Agents;
using GameServer.Application.Session.Navigation.Agents.Context;
using GameServer.Domain.Behaviors.Stateless;
using GameServer.Domain.NPC.Factory;
using GameServer.Domain.NPC.Meta;
using GameServer.Domain.Services.Ai;
using GameServer.Domain.Services.Navigation.Agent.Base;
using GameServer.Domain.SessionWorld;
using GameServer.Domain.SessionWorld.Interfaces.LightEntitiesSpawnService;
using GameServer.Domain.SessionWorld.Interfaces.ReplicationService.Models.Meta;
using GameServer.GameDefinitions.NPC.DebugNPC.Controller;
using GameServer.СomponentsForLightweightEntities.Common;
using GameServer.СomponentsForLightweightEntities.Network;
using GameServer.СomponentsForLightweightEntities.NPC_Components;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Application.NPC.DebugNpc.Factory
{
    internal class DebugNpcFactory : INpcFactory<Entity>
    {
        private GameRoom _world;

        private readonly IServiceProvider _services;
        private ILightEntitySpawner<Entity> _lightEntitySpawner;



        public DebugNpcFactory(IServiceProvider services, ILightEntitySpawner<Entity> lightEntitySpawner)
        {
            _services= services;
            _lightEntitySpawner = lightEntitySpawner;
        }

        public void Init(GameRoom world)
        {
            _world = world;
        }

        public async Task<Entity> CreateDebugNpcAsync()
        {
            var npcPossition_y = await _world.worldQueryService.GetHeightAt(-5, -5);
            var npcPossition = new Vector3(-5, npcPossition_y, -5);

            var navAgent = _world.NavWorld.GetStatelessNavAgent(()=>new NavAgentContext(),out var agentContext);

            var hitBoxdata = new HitboxData
            {
                ShapeType = Application.Components.GameObjectsComponents.HitBoxes.Meta.Enums.HitboxShapeType.Capsule
            };
            hitBoxdata.Shape.Capsule = new Application.Components.GameObjectsComponents.HitBoxes.Meta.Model.CapsuleHitboxData();
            hitBoxdata.Shape.Capsule.Radius = 0.5f;
            hitBoxdata.Shape.Capsule.Height = 3f;
            hitBoxdata.Shape.Capsule.Center = new Vector3(0, 1.5f, 0);

            var aiController = new DebugNpcAiController(_world);

            var newPossition = new Vector3(npcPossition.X + 1, npcPossition.Y, npcPossition.Z-12);

            ((StatelessNavAgent)navAgent).SetDestenitionPoint(ref agentContext, newPossition);

            var NPC = _lightEntitySpawner.CreateEntity()
                 .With<NPCTag>()
                 .With<NetworkLinkedTag>()
                 .With<HittableTag>()
                 .With(new NpcAiControllerComponent { AiController = aiController })
                 .With(new AiModulesComponent { Modules = new[] {
                    new WalkableAiModule(_world)
                 }
                 })
                 .With(new NavAgentComponent<NavAgentContext> { StatelesNavAgent = (StatelessNavAgent)navAgent, Context = agentContext })
                 .With(new HPComponent { HP = 100 })
                 .With(new ObjectControllerComponent { ObjectController = new DebugNPCController(_world) })
                 .With(new LightHitBoxComponent { Data = hitBoxdata })
                 .With(new ObjectTypeComponent { ObjectType = ObjectType.Npc })
                 .With(new RelationshipTypeComponent { BehaviorType = NpcType.Aggressive })
                 .With(new PossitionComponent { Position = npcPossition })
                 .With<RotationComponent>()
                 .Build();



            return NPC;
        }
    }
}
