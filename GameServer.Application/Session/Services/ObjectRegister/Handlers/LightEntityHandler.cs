using EntityLib.Models;
using GameServer.Application.Session.Services.LigthEntityStashsProfider;
using GameServer.Domain.SessionWorld.Interfaces;
using GameServer.Domain.SessionWorld.Interfaces.ReplicationService;
using GameServer.Domain.SessionWorld.Interfaces.ReplicationService.Models;
using GameServer.Domain.SessionWorld.Interfaces.ReplicationService.Models.Meta;
using GameServer.Domain.SessionWorld.Interfaces.ReplicationService.Models.Spawn.Payload;
using GameServer.Domain.SessionWorld.Interfaces.ReplicationService.Models.Spawn.Payload.NPC;
using GameServer.Domain.SessionWorld.Interfaces.ReplicationService.Models.Spawn.Payload.Projectile;
using GameServer.Domain.SessionWorld.Services.ObjectRegister.Interfaces;
using GameServer.СomponentsForLightweightEntities.Common;
using GameServer.СomponentsForLightweightEntities.NPC_Components;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Application.Session.Services.ObjectRegister.Handlers
{
    internal class LightEntityHandler : IObjectHandler<Entity, uint>, IReplicationModule<Entity>
    {
        public Type StoragedType => typeof(Entity);
        public Type ProcessedType => typeof(Entity);

        public event Action<ServerEvent> OnReplication;

        private readonly StashsProfider _profider;
        private Stash<IDComponent> _idStahs;
        private Stash<ObjectTypeComponent> _objectTypeStash;
        private Stash<PossitionComponent> _possitionStash;
        private Stash<RotationComponent> _rotationStash;
        private Stash<RelationshipTypeComponent> _behaviorStash;
        private Stash<HPComponent> _hpCompoennt;


        private Dictionary<uint, Entity> _enitiesStorage = new();

        private bool _isInited = false;


        private const ushort _TEMP_NPC_PREFAB_ID = 1;

        public LightEntityHandler(StashsProfider profider)
        {
            _profider = profider;
        }

        private void InitStashes()
        {
            _idStahs = _profider.GetStash<IDComponent>();
            _objectTypeStash = _profider.GetStash<ObjectTypeComponent>();
            _possitionStash = _profider.GetStash<PossitionComponent>();
            _rotationStash = _profider.GetStash<RotationComponent>();
            _behaviorStash = _profider.GetStash<RelationshipTypeComponent>();
            _hpCompoennt = _profider.GetStash<HPComponent>();

            _isInited = true;
        }

        public void Add(Entity newObject)
        {
            if(!_isInited)
                InitStashes();

            ref var idComponent = ref _idStahs.Get(newObject);

            _enitiesStorage.Add(idComponent.ObjectId, newObject);

            try
            {
                ref var objectTypeComponent = ref _objectTypeStash.Get(newObject);
                ref var possitionComponent = ref _possitionStash.Get(newObject);
                ref var rotationComponent = ref _rotationStash.Get(newObject);



                var payload = new SpawnPayload();
                switch (objectTypeComponent.ObjectType)
                {
                    case ObjectType.Projectile:

                        var projjectilePayload = new ProjectilePayload
                        {
                            prefabId = 1,
                            Position = possitionComponent.Position,
                            Rotation = rotationComponent.Rotation,
                        };

                        payload.projectilePayload = projjectilePayload;

                        break;
                    case ObjectType.Npc:
                        ref var behaviorComponent = ref _behaviorStash.Get(newObject);
                        ref var hpComponent = ref _hpCompoennt.Get(newObject);

                        var npcPayload = new NpcPayload
                        {
                            Position = possitionComponent.Position,
                            Rotation = rotationComponent.Rotation,
                            HP = hpComponent.HP,
                            PrefabID = _TEMP_NPC_PREFAB_ID,
                            RelationshipType = behaviorComponent.BehaviorType
                        };

                        payload.npcPayload = npcPayload;


                        break;
                }




                OnReplication?.Invoke(ServerEvent.Created(idComponent.ObjectId, objectTypeComponent.ObjectType, payload));
            }
            catch { }
        }

        public void Change(Entity obj)
        {
            if (!_isInited)
                InitStashes();
            throw new NotImplementedException();
        }

        public ReadOnlySpan<Entity> GetAll()
        {
            return null;
        }

        public void Remove(Entity obj)
        {
            if (!_isInited)
                InitStashes();

            ref var idCompoent =ref _idStahs.Get(obj);

            _enitiesStorage.Remove(idCompoent.ObjectId);

            OnReplication?.Invoke(ServerEvent.Removed(idCompoent.ObjectId));
        }

        public Entity Get(uint arg)
        {
            if (!_enitiesStorage.TryGetValue(arg, out var result))
                throw new ArgumentException();

            return result;
        }

        public Entity Remove(uint obj)
        {
            if(!_enitiesStorage.TryGetValue(obj, out var enity)){
                return default;
            }

            _enitiesStorage.Remove(obj);

            OnReplication?.Invoke(ServerEvent.Removed(obj));

            return enity;
        }
    }
}
