using GameServer.Application.Session.Navigation.Convertors;
using GameServer.Application.Session.Navigation.Debug;
using GameServer.Domain.Services.Navigation;
using GameServer.Domain.Services.Navigation.Models;
using GameServer.Domain.SessionWorld;
using GameServer.Navigation.Builder;
using GameServer.Navigation.Builder.Interfaces;
using GameServer.Navigation.Builder.Staps.CountourGeneration.SnapShot;
using GameServer.Navigation.Core.Tiles;
using GameServer.Navigation.Core.Tiles.Meta;
using GameServer.Navigation.NavigationMesh;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Navigation.Core.World
{
    public class NavigationWorld : INavigationWorld, IGameRoomNavigationDebugService
    {
        private readonly NavigationChunkDataConverter _chaunkDataConverter;
        private readonly INavMeshBuildPipline _navMeshBuildPipline;

        private GameRoom _linkedRoom;

        public NavigationWorld(
            NavigationChunkDataConverter chunkDataConverter,
            INavMeshBuildPipline buildPipline)
        {
            _chaunkDataConverter = chunkDataConverter;
            _navMeshBuildPipline = buildPipline;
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

            return new NavigationTile
            {
                Coordinates = new Vector2(x, z),
                TileState = NavigationTileState.Ready,
                NavMesh = new NavMesh(navMeshData)
            };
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
    }
}
