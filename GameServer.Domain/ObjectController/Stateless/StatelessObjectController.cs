using GameServer.Domain.SessionWorld;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Domain.Behaviors.Stateless
{
    public abstract class StatelessObjectController<TTarget> : IObjectController
    {
        protected GameRoom _linkedRoom;

        public StatelessObjectController(GameRoom linkedRoom)
        {
            _linkedRoom = linkedRoom;
        }
    }
}
