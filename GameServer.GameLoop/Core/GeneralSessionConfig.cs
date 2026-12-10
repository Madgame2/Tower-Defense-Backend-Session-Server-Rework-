using GameServer.GameLoop.Core.Simultaion.Meta.Base;
using GameServer.GameLoop.Core.Systems;
using GameServer.GameLoop.Core.Systems.GamePlay;
using GameServer.GameLoop.Core.Systems.NetworkSystems;
using GameServer.GameLoop.Core.Systems.NPC._TEMP;
using GameServer.GameLoop.Core.Systems.NPC.Movement;
using GameServer.GameLoop.Core.Systems.NPC.NavSystems;
using GameServer.GameLoop.Core.Systems.Physical;
using GameServer.GameLoop.Core.Systems.Projectiles;
using GameServer.GameLoop.Core.Systems.Replication;
using GameServer.GameLoop.Core.Systems.ResolveSystems;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.GameLoop.Core
{
    public class GeneralSessionConfig : SimulationConfig
    {
        public override void Configure()
        {
            Register<ApplyPlayerInputSystem>();

            Register<MovementSystem>();
            Register<ProcessPlayerJumpSystem>();
            Register<RotatePlayerSystem>();
            Register<SetPlayerLookAtSystem>();
            Register<ProcessAlternativePlayerActionSystem>();
            Register<ProcessPrimaryPlayerActionSystem>();

            Register<LightEntityGravitySystem>();
            Register<GravitySystem>();
            Register<VelocityToPositionSystem>();
            
            Register<PlayerUpperBodyResolveSystem>();
            Register<SpawnPointAnchorResolveSystem>();
            Register<VertivalResolveSystem>();
            Register<HorizontalResolveSystem>();
            Register<PlayerMoveStateResolveSystem>();


            Register<_TempNPCSpawnSystem>();
            Register<NpcAiControllerSystem>();
            Register<NpcNavAgentSystem>();
            Register<NpcVelocityApplySystem>();
            Register<_TempRotateSystem>();

            Register<ProjectileMoveSystem>();
            Register<SyncProjectileRotationSystem>();
            Register<ProjectileHitDetectionSystem>();

            Register<HitEventsDequeue>();
            Register<DeathSystem>();

            Register<SaveEventsSystem>();
            Register<DeleteOldEventsSystem>();

            RegisterNetwork<WorldReplicationBroadcastSystem>();
            RegisterNetwork<EntitystateBroadcastSystem>();
            RegisterNetwork<StateBroadcastSystem>();
        }
    }
}