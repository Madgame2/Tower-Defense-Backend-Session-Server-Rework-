using EntityLib.GameRoomExtentions;
using EntityLib.Models;
using GameServer.Application.NPC.DebugNpc.Factory;
using GameServer.Application.Resources.PrefabsRegesters;
using GameServer.Application.Services.LightEnityesSpawner;
using GameServer.Application.Services.StaticResources;
using GameServer.Application.Session.Services.GameObjectSpawner;
using GameServer.Application.Session.Services.LigthEntityStashsProfider;
using GameServer.Application.Session.Services.ObjectRegister;
using GameServer.Application.Session.Services.ObjectRegister.Handlers;
using GameServer.Application.Session.Services.ObjectRegister.Midleware;
using GameServer.Application.Session.Services.ObjectRegister.Midleware.Configs;
using GameServer.Application.Session.Services.ObjectRegister.Midleware.Meta;
using GameServer.Application.Session.Services.ReplicationService.Registry;
using GameServer.Application.Session.Services.Repositories;
using GameServer.Domain.ColliderSystem.Enum;
using GameServer.Domain.Player;
using GameServer.Domain.Services.EventQueue.EventQueueRegester.Interfaces;
using GameServer.Domain.Services.StaticData;
using GameServer.Domain.Sessions.Events;
using GameServer.Domain.Sessions.Events.Stateshandler;
using GameServer.Domain.Sessions.StateMachine;
using GameServer.Domain.Sessions.StateMachine.StatesGraph.Attributes;
using GameServer.Domain.SessionWorld;
using GameServer.Domain.SessionWorld.ChunksService.ChunkStorage;
using GameServer.Domain.SessionWorld.Generators;
using GameServer.Domain.SessionWorld.Graphs.BiomGraph.Interfaces;
using GameServer.Domain.SessionWorld.Graphs.LandscapeGraph.Interfaces;
using GameServer.Domain.SessionWorld.Graphs.TreeGraph.Factory.Interfaces;
using GameServer.Domain.SessionWorld.Interfaces;
using GameServer.Domain.SessionWorld.Interfaces.LightEntitiesSpawnService;
using GameServer.Domain.SessionWorld.Interfaces.ObjectRegester.Middleware.Meta;
using GameServer.Domain.SessionWorld.Meta.Interfaces;
using GameServer.Domain.SessionWorld.Model;
using GameServer.Domain.SessionWorld.PlayerStorages;
using GameServer.Domain.SessionWorld.PlayerStorages.Interfaces;
using GameServer.Domain.SessionWorld.Routers;
using GameServer.Domain.SessionWorld.Services.IndicesService.IndexesImplement;
using GameServer.Domain.SessionWorld.Services.IndicesService.Storages;
using GameServer.Domain.SessionWorld.Services.ObjectRegister;
using GameServer.Domain.SessionWorld.Services.ObjectRegister.Handlers;
using GameServer.Domain.SessionWorld.Services.ObjectRegister.Interfaces;
using GameServer.Domain.SessionWorld.Services.WorldQuery;
using GameServer.Domain.SessionWorld.Services.WorldQuery.Interfaces;
using GameServer.Domain.SessionWorld.Services.WorldQuery.SearchService.Engine.Interfaces;
using GameServer.GameObjectComponentsAndServices.GameObjectsComponents.Transform;
using GameServer.Navigation.Core.World;
using Microsoft.Extensions.Logging;
using System.Numerics;

namespace GameServer.Application.Sessions.States
{
    [Transition(typeof(SyncState))]
    public class GenerateWorldState : BaseState
    {
        private readonly IChunksSettings _chunksSettings;
        private readonly IQueryExecutor _worldQueryService;
        private readonly ILightEntitySpawner _lightEntitySpawner;
        private readonly IQueryPlanner _queryPlanner;
        private readonly IStaticResourceLoader _staticResourceLoader;
        private readonly ILoggerFactory _loggerFactory;
        private readonly ISessionStaticResources _sessionStaticResources;
        private readonly IEventQueueRegistry _eventQueryRegester;
        private readonly NavigationWorld _navWorld;
        private IChunkGeneratorFactory _chankGeneratorFactory;
        private ILandscapeGraphFactory _landscapeGraphFactory;
        private IBiomGraphFactory _biomGraphFactory;
        private ITreeGraphFactory _treeGraphFactory;
        private IServiceProvider _serviceProvider;

        public GenerateWorldState(IChunksSettings chunksSettings,
            IQueryExecutor worldQueryService,
            IChunkGeneratorFactory chankFactory,
            ILandscapeGraphFactory landscapeGraphFactory,
            IBiomGraphFactory biomGraphFactory,
            ITreeGraphFactory treeGraphFactory,
            IQueryPlanner queryPlanner,
            IStaticResourceLoader statickResourceLoader,
            ILoggerFactory loggerFactory,
            IGameObjectSpawner gameObjectSpawner,
            ILightEntitySpawner lightEntitySpawner,
            ISessionStaticResources sessionStaticResources,
            IEventQueueRegistry eventRegester,
            NavigationWorld navWorld,
            IServiceProvider serviceProvider)
        {
            _worldQueryService = worldQueryService;
            _chunksSettings = chunksSettings;
            _chankGeneratorFactory = chankFactory;
            _landscapeGraphFactory = landscapeGraphFactory;
            _biomGraphFactory = biomGraphFactory;
            _treeGraphFactory = treeGraphFactory;
            _queryPlanner = queryPlanner;
            _staticResourceLoader = statickResourceLoader;
            _loggerFactory = loggerFactory;
            _lightEntitySpawner = lightEntitySpawner;
            _sessionStaticResources = sessionStaticResources;
            _eventQueryRegester = eventRegester;
            _navWorld = navWorld;
            _serviceProvider = serviceProvider;
        }

        public override void Configure(StateEventHandler handlers)
        {
            base.Configure(handlers);

            handlers.Register<PlayerConnected>(async (ctx, evt) =>
            {

            });

            handlers.Register<PlayerDisconnected>(async (ctx, evt) =>
            {

            });
        }


        public override async Task OnEnter(GameSession ctx)
        {
            var middlewareDescription = GameRoomMiddlewareConfig.Create();

            var router = new GeneralMathcRouter();
            var worldQueryService = new WorldQueryService(_queryPlanner, _worldQueryService, _sessionStaticResources);
            var replicationRegister = new ReplicationRegistry();
            var chunkStorage = new InMemmoryChunkStorage();
            var playersSorage = new InMemmoryPlayerStorage();
            var indexStorage = new InMemmoryIndexStorage();
            var hitBoxRepository = new HitBoxRepository();
            var stahesProfider = new StashsProfider();
            var npcFactory = new DebugNpcFactory(_serviceProvider, (ILightEntitySpawner<Entity>)_lightEntitySpawner);
            var gameObjectSpawner = new GameObjectSpawner(_serviceProvider);

            var services = new RoomServices()
                .Add(replicationRegister)
                .Add(chunkStorage)
                .Add(playersSorage)
                .Add(hitBoxRepository)
                .Add(stahesProfider)
                .Add(indexStorage);

            var pipeline = middlewareDescription.Build(services);

            var objectRegister = new InMemmoryObjectRegister(pipeline);
            var deffoutlObjectRegester = new DefaultObjectRegister();
            deffoutlObjectRegester.BuildContext();



            IObjectHandler[] handlers =
            {
                new ChunkRegisterHandler(chunkStorage, indexStorage),
                new PlayersRegisterHandler(playersSorage, replicationRegister),
                new HitBoxRegesterHandler(hitBoxRepository),
                new LightEntityHandler(stahesProfider),
            };

            var newWorldObject = new GameRoom(_chunksSettings,
                router,
                _worldQueryService,
                _queryPlanner, 
                gameObjectSpawner,
                _lightEntitySpawner,
                worldQueryService,
                objectRegister,
                deffoutlObjectRegester,
                replicationRegister,
                playersSorage,chunkStorage, indexStorage, _eventQueryRegester, _navWorld, npcFactory, handlers);
            
            worldQueryService.GameRoom = newWorldObject;

            var treesIndex = new SpatialGridIndex<StaticTreeData>((treeData) => { return treeData.LocalPosition; });
            newWorldObject.AddIndex(treesIndex);

            CreateWorldGenerationRules(newWorldObject);

            ctx.SetRoom(newWorldObject);
            stahesProfider.Init(newWorldObject);
            _navWorld.Initialize(newWorldObject);
            npcFactory.Init(newWorldObject);
            gameObjectSpawner.Init(newWorldObject);

            await EnterSyncState(ctx);
        }

        private void CreateWorldGenerationRules(GameRoom newWorldObject)
        {
            var chunkGenerator = CreateChunkGenerator();
            newWorldObject.ChunkGenerator = chunkGenerator;
        }

        private SessionChunkGenerator CreateChunkGenerator()
        {
            var landscapeGraph = _landscapeGraphFactory.Create(53523256262632);
            var biomeGraph = _biomGraphFactory.Create(53523256262632);
            var treeGraph = _treeGraphFactory.Create(53523256262632);
            return _chankGeneratorFactory.CreateForSession(landscapeGraph, biomeGraph, treeGraph);
        }

        private static Task EnterSyncState(GameSession session)
        {
            return session.StateMachine.MoveTo<SyncState>();
        }
    }
}
