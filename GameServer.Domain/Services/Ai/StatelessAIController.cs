using GameServer.Domain.Services.Ai.Base;
using GameServer.Domain.SessionWorld;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Domain.Services.Ai
{
    public abstract class StatelessAIController : IAiController
    {
        protected readonly GameRoom LinkedRoom;

        public StatelessAIController(GameRoom linkedRoom)
        {
            LinkedRoom = linkedRoom;
        }

        public abstract Task Tick(float delta, uint objectId);
    }
}
