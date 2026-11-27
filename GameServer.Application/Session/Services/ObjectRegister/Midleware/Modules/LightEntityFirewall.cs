using EntityLib.Models;
using GameServer.Application.Session.Services.LigthEntityStashsProfider;
using GameServer.Domain.SessionWorld.Interfaces.ObjectRegester.Middleware.Context;
using GameServer.Domain.SessionWorld.Interfaces.ObjectRegester.Middleware.Delegates;
using GameServer.Domain.SessionWorld.Interfaces.ObjectRegester.Middleware.Objects;
using GameServer.СomponentsForLightweightEntities.Network;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Application.Session.Services.ObjectRegister.Midleware.Modules
{
    internal class LightEntityFirewall : IObjectMiddleware
    {
        private readonly StashsProfider _profider; 

        public LightEntityFirewall(StashsProfider profider)
        {
            _profider = profider;
        }

        public void Invoke<T>(ObjectContext<T> ctx, ObjectDelegate<T> next)
        {
            if(ctx.Object is Entity lightEntity)
            {
                if (_profider.GetStash<NetworkLinkedTag>().Has(lightEntity))
                    next(ctx);
            }

            return;
        }
    }
}
