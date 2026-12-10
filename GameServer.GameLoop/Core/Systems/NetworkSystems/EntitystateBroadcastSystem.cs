using EntityLib.GameRoomExtentions;
using EntityLib.Models;
using GameServer.Application.Interfaces;
using GameServer.Contracts.UDP.Pakets;
using GameServer.Contracts.WorldStates.EntityState;
using GameServer.Domain.Player;
using GameServer.Domain.SessionWorld;
using GameServer.Domain.UDP.Interfaces;
using GameServer.GameLoop.Core.Simultaion.Steps.Interfaces;
using GameServer.СomponentsForLightweightEntities.Common;
using GameServer.СomponentsForLightweightEntities.NPC_Components;
using GameServer.СomponentsForLightweightEntities.Projectile_components;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;

namespace GameServer.GameLoop.Core.Systems.NetworkSystems
{
    internal class EntitystateBroadcastSystem : INetworkTickable
    {
        private readonly IUdpSender _udpSender;
        private readonly IConnectedClientsStorage _connectedClinetStorage;


        private List<EntityState> _statesBuffer = new();

        private Filter _projectilesFilter;
        private Filter _npcFilter;

        private Stash<IDComponent> _idStash;
        private Stash<PossitionComponent> _positionStash;
        private Stash<RotationComponent> _rotationStash;
        private Stash<HPComponent> _hpStash;
        private Stash<VelocityComponent> _velocityStash;

        public EntitystateBroadcastSystem(IUdpSender udpSender, IConnectedClientsStorage connectedClientsStorage)
        {
            _udpSender = udpSender;
            _connectedClinetStorage = connectedClientsStorage;
        }

        public void OnAwake(GameRoom world)
        {
            _projectilesFilter = Filter.Create()
                .With<ProjectileTag>()
                .With<IDComponent>()
                .With<PossitionComponent>()
                .With<RotationComponent>()
                .Build();

            _npcFilter = Filter.Create()
                .With<NPCTag>()
                .With<IDComponent>()
                .With<PossitionComponent>()
                .With<RotationComponent>()
                .Build();

            _idStash = world.GetStash<IDComponent>();
            _positionStash = world.GetStash<PossitionComponent>();
            _rotationStash = world.GetStash<RotationComponent>();
            _hpStash = world.GetStash<HPComponent>();
            _velocityStash = world.GetStash<VelocityComponent>();
        }


        public void NetworkTick(float delta, uint tick, GameRoom world)
        {
            _statesBuffer.Clear();

            GetProjectilesSnapshots(world);
            GetNpcSnapshots(world);

            ReadOnlySpan<EntityState> entries =
                CollectionsMarshal.AsSpan(_statesBuffer);

            ProcessShapshots(tick, world, entries);
        }

        private void GetNpcSnapshots(GameRoom world)
        {
            foreach (var entity in world.GetEnities(_npcFilter))
            {
                ref var idComponent = ref _idStash.Get(entity);
                ref var positionComponent = ref _positionStash.Get(entity);
                ref var rotationComponent = ref _rotationStash.Get(entity);

                var entityVelocity = _velocityStash.Has(entity) ? _velocityStash.Get(entity).Velocity : Vector3.Zero;

                if (!_hpStash.Has(entity))
                {
                    _statesBuffer.Add(
                        EntityState.NpcSnapshot(
                            idComponent.ObjectId,
                            positionComponent.Position,
                            rotationComponent.Rotation,
                            entityVelocity));

                    return;
                }

                ref var hpComponent = ref _hpStash.Get(entity);

                _statesBuffer.Add(
                        EntityState.NpcSnapshot(
                            idComponent.ObjectId,
                            positionComponent.Position,
                            rotationComponent.Rotation,
                            entityVelocity,
                            hpComponent.HP));
            }
        }

        private void GetProjectilesSnapshots(GameRoom world)
        {
            foreach (var entity in world.GetEnities(_projectilesFilter))
            {
                ref var idComponent = ref _idStash.Get(entity);
                ref var positionComponent = ref _positionStash.Get(entity);
                ref var rotationComponent = ref _rotationStash.Get(entity);

                _statesBuffer.Add(
                    EntityState.ProjectileSnapshot(
                        idComponent.ObjectId,
                        positionComponent.Position,
                        rotationComponent.Rotation));
            }
        }

        private void ProcessShapshots(uint tick, GameRoom world, ReadOnlySpan<EntityState> entries)
        {
            int requiredSize = EntitesStatSnapshotWriter.GetSize(entries);

            byte[] buffer = ArrayPool<byte>.Shared.Rent(requiredSize);

            int written;

            try
            {
                written = EntitesStatSnapshotWriter.WriteSnapshot(
                    entries,
                    tick,
                    buffer.AsSpan(0, requiredSize));

                SendSnapshot(world, buffer.AsMemory(0, written));

            }
            finally
            {
                ArrayPool<byte>.Shared.Return(buffer);
            }
        }

        private void SendSnapshot(GameRoom gameRoom, Memory<byte> memory)
        {
            var players = gameRoom.AllPlayers;

            foreach (var player in players)
            {
                if (!_connectedClinetStorage.TryGet(player.UserId, out var clientConnection))
                    continue;

                if (clientConnection.ConnectionEndPoint == null) continue;

                _udpSender.SendAsync(clientConnection.ConnectionEndPoint,memory);
            }
        }
    }
}
