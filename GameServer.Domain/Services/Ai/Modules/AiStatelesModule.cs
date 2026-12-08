using GameServer.Domain.SessionWorld;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Domain.Services.Ai.Modules
{
    public abstract class AiStatelesModule
    {
        protected GameRoom room;

        public AiStatelesModule(GameRoom room)
        {
            this.room = room;
        }

        public abstract void Process(float delta, uint objectId);
    }
}
