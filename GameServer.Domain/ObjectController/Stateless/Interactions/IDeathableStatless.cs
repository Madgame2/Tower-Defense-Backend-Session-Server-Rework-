using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Domain.ObjectController.Stateless.Interactions
{
    public interface IDeathableStatless<TTarget>
    {
        void DestroyEntity(TTarget entity);
    }
}
