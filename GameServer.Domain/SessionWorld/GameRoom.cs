using GameServer.Application.Session.Services.GameObjectSpawner.Modules.Base;
using GameServer.Domain.ColliderSystem.Core;
using GameServer.Domain.ColliderSystem.Enum;
using GameServer.Domain.NPC.Factory;
using GameServer.Domain.Player;
using GameServer.Domain.Services.EventQueue.EventQueueRegester.Interfaces;
using GameServer.Domain.Services.EventQueue.interfaces;
using GameServer.Domain.Services.Navigation;
using GameServer.Domain.SessionWorld.ChunksService.ChunkStorage;
using GameServer.Domain.SessionWorld.ChunksService.ChunkStorage.Interfaces;
using GameServer.Domain.SessionWorld.Generators;
using GameServer.Domain.SessionWorld.Interfaces;
using GameServer.Domain.SessionWorld.Interfaces.LightEntitiesSpawnService;
using GameServer.Domain.SessionWorld.Interfaces.ObjectRegester;
using GameServer.Domain.SessionWorld.Interfaces.ReplicationService;
using GameServer.Domain.SessionWorld.Interfaces.ReplicationService.Models;
using GameServer.Domain.SessionWorld.Interfaces.ReplicationService.ReplicationLog;
using GameServer.Domain.SessionWorld.Meta.Interfaces;
using GameServer.Domain.SessionWorld.Model;
using GameServer.Domain.SessionWorld.PlayerStorages;
using GameServer.Domain.SessionWorld.PlayerStorages.Interfaces;
using GameServer.Domain.SessionWorld.Services.IndicesService.Interfaces;
using GameServer.Domain.SessionWorld.Services.IndicesService.Storages;
using GameServer.Domain.SessionWorld.Services.ObjectRegister;
using GameServer.Domain.SessionWorld.Services.ObjectRegister.Interfaces;
using GameServer.Domain.SessionWorld.Services.WorldQuery;
using GameServer.Domain.SessionWorld.Services.WorldQuery.Interfaces;
using GameServer.Domain.SessionWorld.Services.WorldQuery.SearchService.Engine.Interfaces;
using GameServer.Domain.SessionWorld.Services.WorldQuery.SearchService.RegistryContext.Intrerfaces;
using GameServer.Domain.ValueObjects;
using Microsoft.Extensions.Logging;
using System.Numerics;
using System.Reflection.Metadata;

namespace GameServer.Domain.SessionWorld
{
    public class GameRoom
    {
        private SessionChunkGenerator _chunkGenerator;
        private readonly IChunkStorage _chunkStorage;
        private readonly IChunksSettings _chunksSettings;
        private readonly IPlayersStorage _playersStorage;
        private readonly IWorldQueryService _worldQueryService;
        private readonly ILightEntitySpawner _lightEntitySpawner;
        private readonly IPacketRouter _packetRouter;
        private readonly IIndexStorage _indicesStorage;
        private readonly IGameObjectSpawner _gameObjectSpawner;
        private readonly IObjectRegistry _objectRegistry;
        private readonly IObjectRegesterContext _objectRegesterContext;
        private readonly IReplicationRegistry _replicationRegistry;
        private readonly IEventQueueRegistry _EventQueueRegester;
        private readonly INavigationWorld _navWorld;
        private readonly INpcFactory _npcFactory;

        private ReplicationLog _logs;

        public IObjectRegesterContext ObjectRegesterContext { get => _objectRegesterContext; }
        public IReplicationRegistry ReplicationRegistry { get => _replicationRegistry; }
        public IPacketRouter Router { get => _packetRouter; }
        public IObjectRegistry ObjectRegistry { get => _objectRegistry; }
        public IIndexStorage IndexStorage { get => _indicesStorage; }
        public IGameObjectSpawner GameObjectSpawner { get => _gameObjectSpawner; }
        public IWorldQueryService worldQueryService { get => _worldQueryService; }
        public INavigationWorld NavWorld { get=> _navWorld; }
        public ILightEntitySpawner LightEntitySpawner { get=> _lightEntitySpawner; }
        public INpcFactory NpcFactory { get => _npcFactory; }

        public SessionChunkGenerator ChunkGenerator
        {
            get => _chunkGenerator;
            set
            {
                if (_chunkGenerator == null)
                    _chunkGenerator = value;
            }
        }
        public ReplicationLog Logs { get => _logs; }

        public Player.Player[] AllPlayers { get => _playersStorage.GetAll(); }
        public IEventQueueRegistry EventsRegester { get => _EventQueueRegester; }

        public GameRoom(
            IChunksSettings chunksSettings,
            IPacketRouter packetRouter,
            IQueryExecutor queryExecuteEngine,
            IQueryPlanner queryPlanner,
            IGameObjectSpawner gameObjectSpawner,
            ILightEntitySpawner lightEntitySpawner,
            IWorldQueryService worldQueryService,
            IObjectRegistry objectRegistry,
            IObjectRegesterContext regesterContext,
            IReplicationRegistry replicationRegistry,
            IPlayersStorage playersStorage,
            IChunkStorage chunkStorage,
            IIndexStorage indexStorage,
            IEventQueueRegistry eventRegester,
            INavigationWorld navigationWorld,
            INpcFactory npcFactory,
            IEnumerable<IObjectHandler> handlers
            )
        {
            _chunksSettings = chunksSettings;
            _packetRouter = packetRouter;
            _gameObjectSpawner = gameObjectSpawner;
            _worldQueryService = worldQueryService;
            _objectRegistry = objectRegistry;
            _replicationRegistry = replicationRegistry;
            _lightEntitySpawner = lightEntitySpawner;
            _objectRegesterContext = regesterContext;
            _EventQueueRegester = eventRegester;
            _navWorld = navigationWorld;
            _npcFactory = npcFactory;

            _chunkStorage = chunkStorage;
            _playersStorage = playersStorage;
            _indicesStorage = indexStorage;
            _logs = new ReplicationLog();

            var contex = new GameRoomContext(_chunkStorage, chunksSettings, _playersStorage, _indicesStorage);

            _lightEntitySpawner.Init(this);

            RegistHandlers(handlers);
        }

        private void RegistHandlers(IEnumerable<IObjectHandler> handlers)
        {
            foreach (var handler in handlers)
            {
                _objectRegistry.RegisterHandler(handler);

                if(handler is IReplicationModule ripticationHandler)
                {
                    _replicationRegistry.RegisterModule(ripticationHandler);
                }
            }
        }

        public void AddIndex<T, TQuery>(IIndex<T, TQuery> indexsystem)
        {
            _indicesStorage.Add(indexsystem);
        }

        public async Task<Chank> GetOrGenerateChunkByPivotAsync(Vector2 pivot)
        {
            var chunk = _chunkStorage.Get(pivot);

            if (chunk != null)
                return chunk;

            chunk = await _chunkGenerator.CreateChankAsync(pivot);

            _objectRegistry.Add(chunk);

            return chunk;
        }

        public Task<Chank> GetOrGenerateChunkByWorldPositionAsync(float worldX, float worldZ)
        {
            var pivot = CalculateChunkPivot(worldX, worldZ);

            return GetOrGenerateChunkByPivotAsync(pivot);
        }

        private Vector2 CalculateChunkPivot(float worldX, float worldZ)
        {
            var chunkSize = _chunksSettings.ChunkSize;
            var chunkPivot = _chunksSettings.Pivot;

            float adjustedX = worldX + (chunkSize * chunkPivot.X);
            float adjustedZ = worldZ + (chunkSize * chunkPivot.Y);

            float chunkGridX = MathF.Floor(adjustedX / chunkSize);
            float chunkGridZ = MathF.Floor(adjustedZ / chunkSize);

            float pivotX = chunkGridX;
            float pivotZ = chunkGridZ;

            return new Vector2(pivotX, pivotZ);
        }

        public void HandleMoveInputs(string userID, uint lastTick, ReadOnlySpan<PlayerStateSnapShootClient> inputs)
        {
            var player = _playersStorage.Get(userID);

            if (player == null)
                return;

            foreach (var input in inputs)
            {

                player.InputBuffer.AddInput(input);
            }
        }

        public void EnqueuEvent(uint tick,ServerEvent serverEvent)
        {
            _logs.AddEntry(tick, serverEvent);
        }

        public class GameRoomContext
        {
            public IChunkStorage ChunkStorage { get; }
            public IChunksSettings ChunksSettings { get; }
            public IPlayersStorage PlayersStorage { get; }
            public IIndexStorage IndicesStorage { get; }

            public GameRoomContext(IChunkStorage chunkStorage,
                IChunksSettings chunksSettings,
                IPlayersStorage playersStorage,
                IIndexStorage indexStorage)
            {
                ChunksSettings = chunksSettings;
                ChunksSettings = chunksSettings;
                PlayersStorage = playersStorage;
                IndicesStorage = indexStorage;
            }
        }
    }
}
