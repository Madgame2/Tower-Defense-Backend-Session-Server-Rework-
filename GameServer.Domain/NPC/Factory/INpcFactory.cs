using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Domain.NPC.Factory
{
    public interface INpcFactory
    {
    }

    public interface INpcFactory<T> : INpcFactory
    {
        Task<T> CreateDebugNpcAsync();
    }
}
