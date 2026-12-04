using GameServer.Application.Interfaces;
using GameServer.Application.Messaging;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Application.RpcControllers
{
    internal class InitConnectionController
    {
        private readonly IConnectedClientsStorage _connectedClientsStorage;
        private readonly ILogger<InitConnectionController> _logger;

        public InitConnectionController(ILogger<InitConnectionController> logger, IConnectedClientsStorage connectedClientsStorage)
        {
            _connectedClientsStorage = connectedClientsStorage;
            _logger = logger;
        }

        public async Task SetClinetReady(WsMessageContext context)
        {
            if(!_connectedClientsStorage.TryGet(context.ConnectionContext.UserId, out var clientConnection))
            {
                _logger.LogError($"Not found connection for client with id {context.ConnectionContext.UserId}");
                return;
            }

            clientConnection?.SetClientReady();
        }
    }
}
