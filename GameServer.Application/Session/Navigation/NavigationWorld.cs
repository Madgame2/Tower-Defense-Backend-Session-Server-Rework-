using GameServer.Application.Session.Navigation.Agents;
using GameServer.Application.Session.Navigation.Agents.Context;
using GameServer.Application.Session.Navigation.Agents.Context.Base;
using GameServer.Application.Session.Navigation.Convertors;
using GameServer.Application.Session.Navigation.Debug;
using GameServer.Domain.Services.Navigation;
using GameServer.Domain.Services.Navigation.Agent;
using GameServer.Domain.Services.Navigation.Models;
using GameServer.Domain.SessionWorld;
using GameServer.Navigation.Agent.Tools.AgentProcessor;
using GameServer.Navigation.Builder;
using GameServer.Navigation.Builder.Interfaces;
using GameServer.Navigation.Builder.Staps.CountourGeneration.SnapShot;
using GameServer.Navigation.Core.Tiles;
using GameServer.Navigation.Core.Tiles.Links;
using GameServer.Navigation.Core.Tiles.Links.Meta;
using GameServer.Navigation.Core.Tiles.Meta;
using GameServer.Navigation.NavigationMesh;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.Core.World
{
    public class NavigationWorld : INavigationWorld, IGameRoomNavigationDebugService
    {
        private readonly Dictionary<NavTileBoundaryKey, NavTileBoundary> _boundaries = new();


        private readonly NavigationChunkDataConverter _chaunkDataConverter;
        private readonly INavMeshBuildPipline _navMeshBuildPipline;
        private readonly IServiceProvider _serviceProvider;



        //TEMP
        private NavigatioAgentProcessor _singlitonProcessor;

        private GameRoom _linkedRoom;

        public NavigationWorld(
            NavigationChunkDataConverter chunkDataConverter,
            INavMeshBuildPipline buildPipline,
            IServiceProvider serviceProvider)
        {
            _chaunkDataConverter = chunkDataConverter;
            _navMeshBuildPipline = buildPipline;
            _serviceProvider = serviceProvider;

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

            var chunkData = await _linkedRoom.GetOrGenerateChunkAsync(x, z);

            var navigationChankData =
                _chaunkDataConverter.ConvertChunkData(chunkData);

            var navMeshData =
                _navMeshBuildPipline.CreateNavMeshData(navigationChankData);

            return new NavigationTile(new Vector2(x, z), NavigationTileState.Ready, new NavMesh(navMeshData));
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

            return _navMeshBuildPipline.CreateContoursSnapshot(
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
    }
}
