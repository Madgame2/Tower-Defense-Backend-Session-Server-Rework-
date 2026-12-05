using GameServer.Application.DebugTool.Navigation;
using GameServer.Application.Interfaces;
using GameServer.Application.Messaging;
using GameServer.Application.Session.Navigation.Convertors;
using GameServer.Application.Session.Navigation.Debug;
using GameServer.Contracts.Client.DTO;
using GameServer.Contracts.MessageFormats;
using GameServer.Contracts.ServerMessages;
using GameServer.Contracts.WsMessaging.Base;
using GameServer.Infrastructure.Networking;
using GameServer.Navigation.Builder.Interfaces;
using GameServer.Navigation.Builder.Staps.CountourGeneration.SnapShot;
using GameServer.Navigation.Core.Tiles;

namespace GameServer.RpcControllers.DebugControllers
{
    public class DebugNavMeshController
    {
        private readonly ILogger<DebugNavMeshController> _logger;
        private readonly ISessionBroadcaster _sessionBroadcaster;
        private readonly IConnectedClientsStorage _connectedClientsStorage;


        public DebugNavMeshController(IConnectedClientsStorage connectedClientsStorage,ISessionBroadcaster sessionBroadcaster, ILogger<DebugNavMeshController> logger)
        {
            _connectedClientsStorage = connectedClientsStorage;
            _sessionBroadcaster = sessionBroadcaster;
            _logger = logger;
        }

        public async Task GetNavAreas(WsMessageContext context)
        {
            if (!_connectedClientsStorage.TryGet(context.ConnectionContext.UserId, out var clientConnection))
            {

                _logger.LogError($"Not found connection object for client id: {context.ConnectionContext.UserId}");
                return;
            }

            if (context.Message is not WsRequest request)
                return;

            var message = context.Message;
            var args = message.Data.Deserialize<GetNavMeshArgs>();

            var gameRoom = clientConnection.Session.CurrentRoom;

            if(gameRoom.NavWorld is not IGameRoomNavigationDebugService debugService)
            {
                return;
            }

            var snapShoot = await debugService.GetContoursSnapshotAsync(args.x, args.z);

            var pyload = NavigationContoursDebugMapper.CreateResponse(snapShoot, args.x, args.z);

            var responce = new WsResponce
            {
                RequestId = request.RequestId,
                Code = 200,
                Secsess = true,
                Data = pyload
            };

            _sessionBroadcaster.SendToPlayer(clientConnection, responce, MessageFormat.Json);
        }

        public async Task GetNavMesh(WsMessageContext context)
        {
            if (!_connectedClientsStorage.TryGet(context.ConnectionContext.UserId, out var clientConnection)) {

                _logger.LogError($"Not found connection object for client id: {context.ConnectionContext.UserId}");
                return;
            }

            if (context.Message is not WsRequest request)
                return;

            var message = context.Message;
            var args = message.Data.Deserialize<GetNavMeshArgs>();

            var gameRoom = clientConnection.Session.CurrentRoom;

            var navTile = gameRoom.NavWorld.GetNavTile(args.x, args.z);

            var responcePayload = NavigationTileDebugMapper.CreateResponse((NavigationTile)navTile);
            var responce = new WsResponce
            {
                RequestId = request.RequestId,
                Code = 200,
                Secsess = true,
                Data = responcePayload
            };

            _sessionBroadcaster.SendToPlayer(clientConnection, responce, MessageFormat.Json);
        }
    }
}
