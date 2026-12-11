using GameServer.Navigation.Core.Tiles.Notification.Delegates;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Core.Tiles.Notification
{
    public interface INavTileChangeable
    {
        public event NavTileUpdate OnNavTileUpdate;
    }
}
