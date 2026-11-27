using EntityLib.GameRoomExtentions;
using EntityLib.Infrastructure;
using EntityLib.Models;
using GameServer.Domain.SessionWorld;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Application.Session.Services.LigthEntityStashsProfider
{
    public class StashsProfider
    {
        private GameRoom _linkedRoom;
        private bool _isInited = false;

        public void Init(GameRoom linkedRoom)
        {
            _linkedRoom = linkedRoom;
            _isInited = true;
        }

        public Stash<T> GetStash<T>() where T : struct, IComponent
        {
            if( _isInited )
                return _linkedRoom.GetStash<T>();

            return null;
        }
    }
}
