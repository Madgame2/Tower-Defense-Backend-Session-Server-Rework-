using GameServer.Domain.Services.Navigation.Models;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Domain.Services.Navigation
{
    public interface INavigationWorld
    {
        INavigatonTile GetNavTile(int x, int z);
        INavigatonTile GetNavTile(Vector2 tilePossition);

        Task<INavigatonTile> GetNavTileAsync(int x, int z);
        Task<INavigatonTile> GetNavTileAsync(Vector2 tilePossition);

    }
}
