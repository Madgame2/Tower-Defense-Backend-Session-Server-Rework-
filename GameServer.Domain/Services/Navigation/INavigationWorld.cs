using GameServer.Application.Session.Navigation.Agents.Context.Base;
using GameServer.Domain.Services.Navigation.Agent;
using GameServer.Domain.Services.Navigation.Models;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Domain.Services.Navigation
{
    public interface INavigationWorld
    {
        INavigationAgent GetStatelessNavAgent<T>(Func<T> contextFactory, out T createdContext) where T : INavAgentContext;
        INavigationAgent CreateStatefullNavAgent();

        INavigatonTile GetNavTile(int x, int z);
        INavigatonTile GetNavTile(Vector2 tilePossition);

        Task<INavigatonTile> GetNavTileAsync(int x, int z);
        Task<INavigatonTile> GetNavTileAsync(Vector2 tilePossition);

    }
}
