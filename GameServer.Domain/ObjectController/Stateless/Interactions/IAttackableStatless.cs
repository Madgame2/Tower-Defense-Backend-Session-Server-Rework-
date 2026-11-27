using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Domain.ObjectController.Stateless.Interactions
{
    public interface IAttackableStatless<TTarget>
    {
        void TakeDamage(TTarget Entity, float damage);
    }
}
