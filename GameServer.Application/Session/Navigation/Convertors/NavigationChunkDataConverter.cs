using GameServer.Application.Components.GameObjectsComponents;
using GameServer.Application.Components.GameObjectsComponents.HitBoxes.Meta;
using GameServer.Application.Components.GameObjectsComponents.HitBoxes.Meta.Enums;
using GameServer.Domain.SessionWorld.Interfaces;
using GameServer.Domain.SessionWorld.Model;
using GameServer.Navigation.Core.Geometry.HitBox;
using GameServer.Navigation.Core.Input;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Application.Session.Navigation.Convertors
{
    public class NavigationChunkDataConverter
    {
        private readonly ISessionStaticResources _staticResources;

        public NavigationChunkDataConverter(ISessionStaticResources staticResources)
        {
            _staticResources = staticResources;
        }

        public NavigationChunkData ConvertChunkData(Chank chankData)
        {
            ArgumentNullException.ThrowIfNull(chankData);

            var obstacles = new NavigationObstacleData[chankData.Trees.Count];

            var obstacleGameObject = _staticResources.GetByName("Tree_1");

            if (obstacleGameObject == null)
                throw new InvalidOperationException("Tree_1 prefab not found.");

            bool hasComponent = obstacleGameObject.TryGetComponents<HitBoxComponent>(
                out List<HitBoxComponent> components);

            if (!hasComponent || components.Count == 0)
                throw new InvalidOperationException(
                    "Tree_1 does not contain HitBoxComponent.");

            var ComponentHitBox = components[0].Data;

            for (int i = 0; i < chankData.Trees.Count; i++)
            {
                StaticTreeData tree = chankData.Trees[i];

                Vector3 position = new Vector3(
                        tree.LocalPosition.X,
                        0,
                        tree.LocalPosition.Y);

                HitBoxData hitBox = ConvertHitbox(ComponentHitBox);

                obstacles[i] = new NavigationObstacleData(
                                    position,
                                    tree.Rotation,
                                    hitBox);
            }


            return new NavigationChunkData(
                (int)chankData.Position.X,
                (int)chankData.Position.Y,
                chankData.Size,
                chankData.Pivot,
                chankData.HeightMap,
                Array.Empty<byte>(),
                obstacles);
        }

        private GameServer.Navigation.Core.Geometry.HitBox.HitBoxData ConvertHitbox(
            GameServer.Application.Components.GameObjectsComponents.HitBoxes.Meta.HitboxData componentHitBox)
        {
            if (componentHitBox.ShapeType != HitboxShapeType.Capsule)
            {
                throw new NotSupportedException(
                    $"Hitbox shape '{componentHitBox.ShapeType}' is not supported by Navigation.");
            }

            var source = componentHitBox.Shape.Capsule;

            var result = new GameServer.Navigation.Core.Geometry.HitBox.HitBoxData
            {
                hitBoxType = GameServer.Navigation.Core.Geometry.HitBox.Meta.HitBoxType.Capsule
            };

            result.CapsuleHitBox =
                new GameServer.Navigation.Core.Geometry.HitBox.Models.CapsuleHitBox
                {
                    Center = source.Center,
                    Rotation = source.Rotation,
                    Radius = source.Radius,
                    Height = source.Height
                };

            result.hitBoxType = GameServer.Navigation.Core.Geometry.HitBox.Meta.HitBoxType.Capsule;

            return result;
        }
    }
}
