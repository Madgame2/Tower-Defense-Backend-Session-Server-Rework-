using EntityLib.Infrastructure;
using EntityLib.Models;
using GameServer.Domain.Behaviors.Stateless;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.СomponentsForLightweightEntities.Common
{
    public struct ObjectControllerComponent : IComponent
    {
        public StatelessObjectController<Entity> ObjectController;
    }
}
