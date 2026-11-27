using EntityLib.Infrastructure;
using GameServer.Application.Components.GameObjectsComponents.HitBoxes.Meta;
using GameServer.Application.Components.GameObjectsComponents.HitBoxes.Meta.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.СomponentsForLightweightEntities.Common
{
    public struct LightHitBoxComponent : IComponent
    {
        public HitboxData Data;
        public HitboxShapeType ShapeType => Data.ShapeType;
    }
}
