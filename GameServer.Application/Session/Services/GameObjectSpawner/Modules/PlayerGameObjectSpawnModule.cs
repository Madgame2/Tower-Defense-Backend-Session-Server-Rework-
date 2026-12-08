using EntityLib.Models;
using GameServer.Application.Characters.Skadi;
using GameServer.Application.Components.GameObjectsComponents;
using GameServer.Application.Components.GameObjectsComponents.HitBoxes.Meta;
using GameServer.Application.Components.GameObjectsComponents.HitBoxes.Meta.Enums;
using GameServer.Application.Components.GameObjectsComponents.HitBoxes.Meta.Model;
using GameServer.Application.Services.LightEnityesSpawner;
using GameServer.Application.Session.Services.GameObjectSpawner.Modules.Base;
using GameServer.Domain.Core.GameObjects;
using GameServer.Domain.Player;
using GameServer.Domain.SessionWorld;
using GameServer.Domain.SessionWorld.Interfaces;
using GameServer.Domain.SessionWorld.Interfaces.LightEntitiesSpawnService;
using GameServer.GameObjectComponentsAndServices.GameObjectsComponents.CharacterController;
using GameServer.GameObjectComponentsAndServices.GameObjectsComponents.Phisycs;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Application.Session.Services.GameObjectSpawner.Modules
{
    public class PlayerGameObjectSpawnModule : IGameObjectSpawnModule<Player>
    {
        private readonly IServiceProvider serviceProvider;

        public PlayerGameObjectSpawnModule(IServiceProvider serviceProvider)
        {
            this.serviceProvider = serviceProvider;
        }

        public void Configure(GameRoom gameRoom,Player gameObject)
        {
            HitBoxComponent hitBox = CreateHitBoxComponent();
            CharacterController characterController = CreateCharacterController(gameRoom, gameObject);
            VelocityComponent velocityComponent = CreateVelocityComponent();

            gameObject.AddComponent(velocityComponent);
            gameObject.AddComponent(hitBox);
            gameObject.AddComponent(characterController);
        }

        private VelocityComponent CreateVelocityComponent()
        {
            return  new VelocityComponent();
        }

        private CharacterController CreateCharacterController(GameRoom gameRoom, Player gameObject)
        {
            var resources = serviceProvider.GetService<ISessionStaticResources>();
            var ligthEntitySpawner = (ILightEntitySpawner<Entity>)gameRoom.LightEntitySpawner;
            return  ActivatorUtilities.CreateInstance<SkadiController>(serviceProvider, ligthEntitySpawner);
        }

        private HitBoxComponent CreateHitBoxComponent()
        {
            var capsuleShapedata = new CapsuleHitboxData();
            capsuleShapedata.Height = 2;
            capsuleShapedata.Radius = 0.5f;
            capsuleShapedata.Center = new Vector3(0, capsuleShapedata.Height / 2, 0);


            var shapeData = new HitboxData();
            shapeData.ShapeType = HitboxShapeType.Capsule;
            shapeData.Shape.Capsule = capsuleShapedata;

            var hitBox = new HitBoxComponent();
            hitBox.Data = shapeData;
            return hitBox;
        }
    }
}
