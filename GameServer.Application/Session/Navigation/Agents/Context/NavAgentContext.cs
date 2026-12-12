using GameServer.Application.Session.Navigation.Agents.Context.Base;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace GameServer.Application.Session.Navigation.Agents.Context
{
    using GameServer.Navigation.Agent.Tools.AgentProcessor.Context;
    using GameServer.Navigation.Agent.Tools.AgentProcessor.Models;
    using System.Buffers;
    using System.Numerics;

    public struct NavAgentContext : INavAgentContext, IAgentProcessorContext
    {
        private float _waypointReachDistance = 0.1f;
        private int _referencePointIndex;
        private int _currentNavTilePathIndex;

        public NavAgentContext()
        {
        }

        public Vector3 CurrentPosition { get; set; }

        public Vector3 DestinationPoint { get; set; }

        public Vector3 DesiredDirection { get; set; }

        public float WaypointReachDistance
        {
            get => _waypointReachDistance;
            set
            {
                ArgumentOutOfRangeException.ThrowIfNegative(value);

                if (!float.IsFinite(value))
                    throw new ArgumentOutOfRangeException(nameof(value));

                _waypointReachDistance = value;
            }
        }

        public bool IsPathRebuildRequired { get; set; }

        // Полный маршрут, состоящий из независимых локальных маршрутов NavTile.
        public NavigationPath? NavigationPath { get; set; }

        // Асинхронное построение нового маршрута.
        public Task<NavAgentContext> PathBuildTask { get; set; }

        // Индекс текущего локального маршрута внутри NavigationPath.
        public int CurrentNavTilePathIndex
        {
            get => _currentNavTilePathIndex;
            set
            {
                ArgumentOutOfRangeException.ThrowIfNegative(value);
                _currentNavTilePathIndex = value;
            }
        }

        // Индекс текущей точки внутри активного локального маршрута.
        public int ReferencePointIndex
        {
            get => _referencePointIndex;
            set
            {
                ArgumentOutOfRangeException.ThrowIfNegative(value);
                _referencePointIndex = value;
            }
        }

        // Текущий локальный маршрут агента.
        public NavTileLocalPath? CurrentNavTilePath
        {
            get
            {
                if (NavigationPath is null)
                    return null;

                if ((uint)_currentNavTilePathIndex >= (uint)NavigationPath.Segments.Length)
                    return null;

                return NavigationPath.Segments[_currentNavTilePathIndex];
            }
        }

        public Vector3 PathBuildDestination { get; internal set; }

        public void ResetPath()
        {
            NavigationPath = null;

            _currentNavTilePathIndex = 0;
            _referencePointIndex = 0;

            DesiredDirection = Vector3.Zero;
        }
    }
}
