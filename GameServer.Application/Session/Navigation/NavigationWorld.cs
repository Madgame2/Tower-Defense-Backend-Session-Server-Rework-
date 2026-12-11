using GameServer.Application.Session.Navigation.Agents;
using GameServer.Application.Session.Navigation.Agents.Context;
using GameServer.Application.Session.Navigation.Agents.Context.Base;
using GameServer.Application.Session.Navigation.Convertors;
using GameServer.Application.Session.Navigation.Debug;
using GameServer.Domain.Services.Navigation;
using GameServer.Domain.Services.Navigation.Agent;
using GameServer.Domain.Services.Navigation.Models;
using GameServer.Domain.SessionWorld;
using GameServer.Domain.SessionWorld.Meta.Interfaces;
using GameServer.Navigation.Agent.Tools.AgentProcessor;
using GameServer.Navigation.Builder;
using GameServer.Navigation.Builder.NavMeshBuilder.Interfaces;
using GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.SnapShot;
using GameServer.Navigation.Core.Input;
using GameServer.Navigation.Core.Tiles;
using GameServer.Navigation.Core.Tiles.Builders.ConnectionsBuilder;
using GameServer.Navigation.Core.Tiles.Builders.MetaDataBuilder;
using GameServer.Navigation.Core.Tiles.Builders.Models;
using GameServer.Navigation.Core.Tiles.Factory;
using GameServer.Navigation.Core.Tiles.Links;
using GameServer.Navigation.Core.Tiles.Links.Meta;
using GameServer.Navigation.Core.Tiles.Meta;
using GameServer.Navigation.NavigationMesh;
using GameServer.Navigation.NavigationMesh.Query;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Numerics;
using System.Reflection.Metadata.Ecma335;
using System.Text;
using static System.Net.WebRequestMethods;

namespace GameServer.Navigation.Core.World
{
    public class NavigationWorld : INavigationWorld, IGameRoomNavigationDebugService
    {
        private readonly ConcurrentDictionary<NavTileBoundaryKey, NavTileBoundary> _boundaries = new();
        private readonly ConcurrentDictionary<NavTileCoordinates, Lazy<NavigationTile>> _navigationTiles = new();
        private readonly Dictionary<NavTileCoordinates, Task> _tileGenerationTasks = new();

        private readonly object _tilesLock = new();


        private readonly NavigationChunkDataConverter _chaunkDataConverter;
        private readonly INavMeshBuildPipline _navMeshBuildPipeline;
        private readonly INavTileMetadataBuilder _metadataBuilder;
        private readonly INavTileFactory _tileFactory;
        private readonly INavTileBoundaryBuilder _navTileBoundaryBulder;
        private readonly IChunksSettings _chunksSettings;

        private readonly NavMeshQuery _navMeshQuery;

        //TEMP
        private NavigatioAgentProcessor _singlitonProcessor;

        private GameRoom _linkedRoom;

        public NavigationWorld(
            NavigationChunkDataConverter chunkDataConverter,
            NavMeshQuery navMeshQuery,
            INavMeshBuildPipline buildPipline,
            INavTileMetadataBuilder metadataBuilder,
            INavTileFactory tileFactory,
            INavTileBoundaryBuilder navTileBoundaryBuilder,
            IChunksSettings chunksSettings,
            IServiceProvider serviceProvider)
        {
            _chaunkDataConverter = chunkDataConverter;
            _navMeshBuildPipeline = buildPipline;
            _metadataBuilder = metadataBuilder;
            _tileFactory = tileFactory;
            _navTileBoundaryBulder = navTileBoundaryBuilder;
            _chunksSettings = chunksSettings;
            _navMeshQuery = navMeshQuery;

            _singlitonProcessor = ActivatorUtilities.CreateInstance<NavigatioAgentProcessor>(serviceProvider, this);
        }

        public void Initialize(GameRoom room)
        {
            _linkedRoom = room
                ?? throw new ArgumentNullException(nameof(room));
        }

        public INavigatonTile GetNavTile(int x, int z)
        {
            return GetNavTileAsync(x, z).GetAwaiter().GetResult();
        }

        public INavigatonTile GetNavTile(Vector2 tilePossition)
        {
            return GetNavTile(
                (int)tilePossition.X,
                (int)tilePossition.Y);
        }

        public async Task<INavigatonTile> GetNavTileAsync(int x, int z)
        {
            if (_linkedRoom == null)
                throw new InvalidOperationException(
                    "NavigationWorld has not been initialized.");

            return await GetOrCreatenavTileAsync(x, z);
        }

        private async Task<INavigatonTile> GetOrCreatenavTileAsync(int x, int z)
        {
            var coordinates = new NavTileCoordinates(x, z);

            NavigationTile navTile = _navigationTiles.GetOrAdd(
                coordinates,
                key => new Lazy<NavigationTile>(
                    () => _tileFactory.Create(key, GetTileBounds()),
                    LazyThreadSafetyMode.ExecutionAndPublication))
                .Value;

            if (navTile.TryBeginBuild(out Task readyTask))
            {
                _ = BuildAndPublishNavTileAsync(navTile);
            }

            await readyTask;

            return navTile;
        }

        private NavigationTileBounds GetTileBounds()
        {
            return new NavigationTileBounds(_chunksSettings.ChunkSize, _chunksSettings.Pivot);
        }

        private async Task BuildAndPublishNavTileAsync(NavigationTile navTile)
        {
            try
            {
                while (true)
                {

                    int sourceRevision = navTile.SourceRevision;

                    var result = await BuildNavTileAsync(navTile.Coordinates);

                    var metadata = BuildMetadata(result);

                    var completeResult = new NavTileBuildResult(
                                result.navMesh,
                                result.query,
                                metadata,
                                result.tileBounds);

                    if (!navTile.TryApplyBuildResult(completeResult, sourceRevision))
                    {
                        // Исходные данные изменились.
                        // Отбрасываем результат и строим заново.
                        continue;
                    }

                    RefreshTileBoundaries(navTile);

                    if (navTile.TryCompleteBuild(sourceRevision))
                        return;
                }
            }
            catch (Exception exception)
            {
                navTile.FailBuild(exception);
            }
        }

        private void RefreshTileBoundaries(NavigationTile tile)
        {
            RefreshBoundary(tile, NavTileDirection.West);
            RefreshBoundary(tile, NavTileDirection.East);
            RefreshBoundary(tile, NavTileDirection.North);
            RefreshBoundary(tile, NavTileDirection.South);
        }

        private void RefreshBoundary(NavigationTile tile, NavTileDirection direction)
        {
            var key = NavTileBoundaryKey.Create(tile.Coordinates, direction);

            var boundary = _boundaries.GetOrAdd(
                key,
                static key => new NavTileBoundary(key));

            if (!_navigationTiles.TryGetValue(key.FirstTile, out var firstLazy) ||
                !_navigationTiles.TryGetValue(key.SecondTile, out var secondLazy))
            {
                boundary.SetWaitingForTiles();
                return;
            }

            var firstTile = firstLazy.Value;
            var secondTile = secondLazy.Value;

            if (firstTile != tile && firstTile.TileState != NavigationTileState.Ready)
            {
                boundary.SetWaitingForTiles();
                return;
            }

            if (secondTile != tile && secondTile.TileState != NavigationTileState.Ready)
            {
                boundary.SetWaitingForTiles();
                return;
            }

            if (!boundary.TryBeginBuild())
                return;

            try
            {
                int firstRevision = firstTile.Revision;
                int secondRevision = secondTile.Revision;

                var connections = _navTileBoundaryBulder.Build(
                    firstTile.Metadata,
                    secondTile.Metadata,
                    key.Axis);

                boundary.ApplyBuildResult(
                    connections,
                    firstRevision,
                    secondRevision);
            }
            catch
            {
                boundary.SetWaitingForTiles();
                throw;
            }
        }

        private NavTileMetadata BuildMetadata(NavTileBuildResult result)
        {
            return _metadataBuilder.Build(
                result.navMesh,
                result.query,
                result.tileBounds);
        }

        public Task<INavigatonTile> GetNavTileAsync(Vector2 tilePossition)
        {
            return GetNavTileAsync(
                (int)tilePossition.X,
                (int)tilePossition.Y);
        }

        public async Task<NavigationContoursSnapshot> GetContoursSnapshotAsync(int x, int z)
        {
            var chunkData =
            await _linkedRoom.GetOrGenerateChunkAsync(x, z);

            var navigationChunkData =
                _chaunkDataConverter.ConvertChunkData(chunkData);

            return _navMeshBuildPipeline.CreateContoursSnapshot(
                navigationChunkData);
        }

        public Task<NavigationContoursSnapshot> GetContoursSnapshotAsync(Vector2 tilePosition)
        {
            return GetContoursSnapshotAsync(
                (int)tilePosition.X,
                (int)tilePosition.Y);
        }

        public INavigationAgent GetStatelessNavAgent<T>(Func<T> contextFactory, out T createdContext)
            where T : INavAgentContext
        {
            createdContext = contextFactory();

            return new StatelesNavAgent(_singlitonProcessor);
        }

        public INavigationAgent CreateStatefullNavAgent()
        {
            throw new NotImplementedException();
        }


        private async Task<NavTileBuildResult> BuildNavTileAsync(NavTileCoordinates coordinates)
        {

            var chunkData = await _linkedRoom.GetOrGenerateChunkAsync(coordinates.X, coordinates.Z);

            var navigationChankData = _chaunkDataConverter.ConvertChunkData(chunkData);

            var navMeshData = _navMeshBuildPipeline.CreateNavMeshData(navigationChankData);

            var navMesh = new NavMesh(navMeshData);

            return new NavTileBuildResult(navMesh, _navMeshQuery, GetTileBounds());
        }
    }
}
