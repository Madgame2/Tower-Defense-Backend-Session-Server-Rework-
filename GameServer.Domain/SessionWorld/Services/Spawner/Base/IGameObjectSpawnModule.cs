using GameServer.Domain.Core.GameObjects;
using GameServer.Domain.SessionWorld;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Application.Session.Services.GameObjectSpawner.Modules.Base
{


    public interface IGameObjectSpawnModule<T> where T: GameObject
    {
        void Configure(GameRoom room, T gameObject);
    }
}
