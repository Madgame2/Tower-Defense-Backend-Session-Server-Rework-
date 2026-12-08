using GameServer.Application.Session.Services.GameObjectSpawner.Modules.Base;
using GameServer.Domain.Core.GameObjects;
using GameServer.Domain.SessionWorld;
using GameServer.Domain.SessionWorld.Interfaces;
using GameServer.GameObjectComponentsAndServices.GameObjectsComponents.Transform;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Application.Session.Services.GameObjectSpawner
{
    public class GameObjectSpawner : IGameObjectSpawner
    {
        private readonly IServiceProvider _serviceProvider;
        private GameRoom _room;

        public GameObjectSpawner(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        public void Init(GameRoom gameRoom)
        {
            _room = gameRoom;
        }

        public T Spawn<T>() where T : GameObject
        {
            return Spawn<T>(Array.Empty<object>());
        }

        public T Spawn<T>(params object[] parameters) where T : GameObject
        {
            var gameObject = ActivatorUtilities.CreateInstance<T>(_serviceProvider,parameters);

            gameObject.AddComponent(new TransformComponent());

            var modules = _serviceProvider.GetServices<IGameObjectSpawnModule<T>>();

            foreach (var module in modules)
                module.Configure(_room,gameObject);

            return gameObject;
        }

        public T Spawn<T>(GameObject prefab) where T : GameObject
        {
            return Spawn<T>(prefab, Array.Empty<object>());

        }

        public T Spawn<T>(
            GameObject prefab,
            params object[] parameters)
            where T : GameObject
        {
            var gameObject = ActivatorUtilities.CreateInstance<T>(
                _serviceProvider,
                parameters);

            gameObject.AddComponent(new TransformComponent());

            // Копируем компоненты префаба.
            foreach (var component in prefab.Components)
            {
                try
                {
                    gameObject.AddComponent(component.Clone());
                }
                catch (NotSupportedException)
                {

                }
            }

            // Настраиваем созданный объект.
            var modules = _serviceProvider
                .GetServices<IGameObjectSpawnModule<T>>();

            foreach (var module in modules)
                module.Configure(_room, gameObject);

            return gameObject;
        }
    }
}
