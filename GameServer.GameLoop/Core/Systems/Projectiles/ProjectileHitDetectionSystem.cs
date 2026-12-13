using EntityLib.GameRoomExtentions;
using EntityLib.Models;
using GameServer.Application.Components.GameObjectsComponents;
using GameServer.Domain.Services.EventQueue.DTO;
using GameServer.Domain.Services.EventQueue.EventQueueRegester.Interfaces;
using GameServer.Domain.Services.EventQueue.interfaces;
using GameServer.Domain.Services.HitBoxColission.Interffaces;
using GameServer.Domain.SessionWorld;
using GameServer.Domain.SessionWorld.Interfaces;
using GameServer.Domain.SessionWorld.Model;
using GameServer.Domain.SessionWorld.Services.WorldQuery.SearchService.Engine.Model;
using GameServer.Domain.SessionWorld.Services.WorldQuery.SearchService.Model;
using GameServer.Domain.SessionWorld.Services.WorldQuery.SearchService.Operators.Extentions;
using GameServer.GameLoop.Core.Simultaion.Steps.Interfaces;
using GameServer.GameObjectComponentsAndServices.GameObjectsComponents.Transform;
using GameServer.СomponentsForLightweightEntities.Common;
using GameServer.СomponentsForLightweightEntities.Projectile_components;
using Microsoft.Extensions.Logging;
using System.Numerics;

namespace GameServer.GameLoop.Core.Systems.Projectiles
{
    internal class ProjectileHitDetectionSystem : ITickable
    {
        private const float TEMP_DAMAGE = 15f;

        private QueryExecutePlan<StaticTreeData> _staticDataQuery;
        private QueryContext<StaticTreeData> _staticDataQueryContext;
        private List<StaticTreeData> _staticObjectsBuffer = new(16);


        private QueryExecutePlan<HitBoxComponent> _dynamicObjectsQuery;
        private QueryContext<HitBoxComponent> _dynmicObjectsQueryContext;
        private List<HitBoxComponent> _dynamicObjectsBuffer = new(16);


        private readonly ISessionStaticResources _staticResources;
        private readonly IHitBoxCollisionService _hitboxCollisionService;
        private readonly ILogger<ProjectileHitDetectionSystem> _logger;
        private IEventQueue<HitObjectEvent> _eventQueue;


        private HitBoxComponent _hitBoxComponent;


        private Filter _projectileFilter;
        private Filter _targetFilter;
        private Stash<IDComponent> _idStash;
        private Stash<PossitionComponent> _possitionStash;
        private Stash<RotationComponent> _rotationStash;
        private Stash<PhysicalObjectTag> _physicalStash;
        private Stash<VelocityComponent> _velocityStash;
        private Stash<PrefabComponent> _prefabStash;
        private Stash<LightHitBoxComponent> _hitboxStash;



        public ProjectileHitDetectionSystem(
            IHitBoxCollisionService collisonService,
            ISessionStaticResources sessionStaticResources,
            ILogger<ProjectileHitDetectionSystem> logger)
        {
            _hitboxCollisionService = collisonService;
            _staticResources = sessionStaticResources;
            _logger = logger;
        }


        public void OnAwake(GameRoom world)
        {
            _eventQueue = world.EventsRegester.GetQueue<HitObjectEvent>();

            _projectileFilter = Filter.Create()
                .With<PrefabComponent>()
                .With<PhysicalObjectTag>()
                .With<ProjectileTag>()
                .With<PossitionComponent>()
                .With<RotationComponent>()
                .Build();

            _targetFilter = Filter.Create()
                .With<IDComponent>()
                .With<PossitionComponent>()
                .With<RotationComponent>()
                .With<HittableTag>()
                .With<LightHitBoxComponent>()
                .Build();

            _idStash = world.GetStash<IDComponent>();
            _possitionStash = world.GetStash<PossitionComponent>();
            _rotationStash = world.GetStash<RotationComponent>();
            _physicalStash = world.GetStash<PhysicalObjectTag>();
            _velocityStash = world.GetStash<VelocityComponent>();
            _prefabStash = world.GetStash<PrefabComponent>();
            _hitboxStash = world.GetStash<LightHitBoxComponent>();

            _staticDataQuery = world.worldQueryService
                .Search<StaticTreeData>()
                .InRadius("projectilePosition", 1f)
                .Build(out _staticDataQueryContext);

            _dynamicObjectsQuery = world.worldQueryService
                .Search<HitBoxComponent>()
                .InRadius("projectilePosition", 5f)
                .Build(out _dynmicObjectsQueryContext);

            var obstacleGameObject = _staticResources.GetByName("Tree_1");
            if (obstacleGameObject != null)
            {
                bool hasCompoent = obstacleGameObject.TryGetComponents<HitBoxComponent>(out List<HitBoxComponent> outCompoents);
                if (hasCompoent)
                {
                    _hitBoxComponent = outCompoents[0];
                }
            }
        }

        public async Task Tick(float delta, uint tick, GameRoom world)
        {
            foreach (var projectile in world.GetEnities(_projectileFilter))
            {
                ref var possitionComponent = ref _possitionStash.Get(projectile);
                ref var rotationComponent = ref _rotationStash.Get(projectile);
                ref var projectilePrefabComponent = ref _prefabStash.Get(projectile);
                ref var projectileIdComponent = ref _idStash.Get(projectile);

                Matrix4x4 projectileTransform =
                    Matrix4x4.CreateScale(Vector3.One) *
                    Matrix4x4.CreateFromQuaternion(rotationComponent.Rotation) *
                    Matrix4x4.CreateTranslation(possitionComponent.Position);

                if (!projectilePrefabComponent.Prefab.TryGetComponent<HitBoxComponent>(out var projectileHitBox))
                {
                    _logger.LogWarning($"Component HitBoxComponent not found in{projectilePrefabComponent.Prefab}");
                    continue;
                }


                _staticDataQueryContext.Set("projectilePosition", possitionComponent.Position);
                world.worldQueryService.ExecuteQuery(_staticDataQuery, _staticDataQueryContext, _staticObjectsBuffer);

                foreach (var staticCandidate in _staticObjectsBuffer)
                {
                    var treePosition = new Vector3(staticCandidate.LocalPosition.X, 0, staticCandidate.LocalPosition.Y);
                    var treeRotation = staticCandidate.Rotation;

                    Matrix4x4 treeTransform =
                        Matrix4x4.CreateScale(staticCandidate.Scale) *
                        Matrix4x4.CreateFromQuaternion(staticCandidate.Rotation) *
                        Matrix4x4.CreateTranslation(treePosition);

                    Matrix4x4 treeHitboxWorldMatrix = _hitBoxComponent.LocalMatrix * treeTransform;

                    if (_hitboxCollisionService.TryComputeContactPoint(
                        in projectileHitBox.Data,
                        in projectileTransform,
                        in _hitBoxComponent.Data,
                        in treeHitboxWorldMatrix,
                        out Vector3 point,
                        out Vector3 normal))
                    {
                        _eventQueue.Enqueue(HitObjectEvent.Static(projectileIdComponent.ObjectId, point, rotationComponent.Rotation));
                    }
                }


                _dynmicObjectsQueryContext.Set("projectilePosition", possitionComponent.Position);
                world.worldQueryService.ExecuteQuery(_dynamicObjectsQuery, _dynmicObjectsQueryContext, _dynamicObjectsBuffer);

                foreach (var dnamicCandidate in _dynamicObjectsBuffer)
                {
                    if (!dnamicCandidate.GameObject.TryGetComponent<TransformComponent>(out var dynamicObjectTransformComponent))
                        continue;

                    Matrix4x4 dyncamicCandidateTransform =
                        Matrix4x4.CreateScale(dynamicObjectTransformComponent.Scale) *
                        Matrix4x4.CreateFromQuaternion(dynamicObjectTransformComponent.Rotation) *
                        Matrix4x4.CreateTranslation(dynamicObjectTransformComponent.Position);

                    if (_hitboxCollisionService.TryComputeContactPoint(
                        in projectileHitBox.Data,
                        in projectileTransform,
                        in dnamicCandidate.Data,
                        in dyncamicCandidateTransform,
                        out Vector3 point,
                        out Vector3 normal))
                    {
                        _eventQueue.Enqueue(HitObjectEvent.GameObject(projectileIdComponent.ObjectId, dnamicCandidate.GameObject.ObjectId, TEMP_DAMAGE, point, rotationComponent.Rotation));
                    }
                }

                foreach (var lightEntity in world.GetEnities(_targetFilter))
                {
                    ref var hittablePossitionComponent = ref _possitionStash.Get(lightEntity);
                    ref var hittableRotationComponent = ref _rotationStash.Get(lightEntity);
                    ref var hitboxComponent = ref _hitboxStash.Get(lightEntity);
                    ref var hittableIdComponent = ref _idStash.Get(lightEntity);

                    Matrix4x4 dyncamicCandidateTransform =
                        Matrix4x4.CreateScale(Vector3.One) *
                        Matrix4x4.CreateFromQuaternion(hittableRotationComponent.Rotation) *
                        Matrix4x4.CreateTranslation(hittablePossitionComponent.Position);

                    if (_hitboxCollisionService.TryComputeContactPoint(
                        in projectileHitBox.Data,
                        in projectileTransform,
                        in hitboxComponent.Data,
                        in dyncamicCandidateTransform,
                        out Vector3 point,
                        out Vector3 normal))
                    {
                        _eventQueue.Enqueue(HitObjectEvent.Entity(projectileIdComponent.ObjectId, hittableIdComponent.ObjectId, TEMP_DAMAGE, possitionComponent.Position, rotationComponent.Rotation));
                    }
                }
            }
        }
    }
}

