using EntityLib.GameRoomExtentions;
using EntityLib.Models;
using GameServer.Domain.ObjectController.Stateless.Interactions;
using GameServer.Domain.SessionWorld;
using GameServer.GameLoop.Core.Simultaion.Steps.Interfaces;
using GameServer.СomponentsForLightweightEntities.Common;
using GameServer.СomponentsForLightweightEntities.Network;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.GameLoop.Core.Systems
{
    public class DeathSystem : ITickable
    {
        private readonly ILogger<DeathSystem> _logger;

        private Filter _lightEntityFilter;

        private Stash<HPComponent> _hpStash;
        private Stash<ObjectControllerComponent> _objectControllerStash;

        public DeathSystem(ILogger<DeathSystem> logger)
        {
            _logger = logger;
        }

        public void OnAwake(GameRoom world)
        {
            _lightEntityFilter = Filter.Create()
                .With<IDComponent>()
                .With<NetworkLinkedTag>()
                .With<ObjectControllerComponent>()
                .With<HPComponent>()
                .Build();

            _hpStash = world.GetStash<HPComponent>();
            _objectControllerStash = world.GetStash<ObjectControllerComponent>();
        }

        public async Task Tick(float delta, uint tick, GameRoom world)
        {
            foreach(var entity in world.GetEnities(_lightEntityFilter))
            {
                ref var hpComponent = ref _hpStash.Get(entity);
                ref var controllerComponent = ref _objectControllerStash.Get(entity);

                if (hpComponent.HP > 0)
                    continue;

                var controller = controllerComponent.ObjectController;
                if (controller is not IDeathableStatless<Entity> deathableController)
                {
                    _logger.LogWarning(
                        $"Entity {entity} with controller {controller} has 0 HP but cannot be destroyed.");

                    continue;
                }

                deathableController.DestroyEntity(entity);
            }
        }
    }
}
