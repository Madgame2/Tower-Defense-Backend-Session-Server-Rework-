using GameServer.Application.Session.Navigation.Agents.Context.Base;
using GameServer.Domain.Services.Navigation.Agent.Base;
using GameServer.Navigation.Agent.Tools.AgentProcessor;
using GameServer.Navigation.Agent.Tools.AgentProcessor.Context;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Numerics;
using System.Text;

namespace GameServer.Application.Session.Navigation.Agents
{
    public class StatelesNavAgent : StatelessNavAgentBase
    {
        private readonly NavigatioAgentProcessor _navAgentProcessor;

        public StatelesNavAgent(NavigatioAgentProcessor navAgentProcessor)
        {
            _navAgentProcessor = navAgentProcessor;
        }

        public override void SetDestenitionPoint<T>(ref T agnetContext, Vector3 destinationPoint)
        {
            agnetContext.DestinationPoint = destinationPoint;
            agnetContext.IsPathRebuildRequired = true;
        }

        public override void Update<T>(ref T navAgentContext)
        {
            if (navAgentContext.IsPathRebuildRequired)
            {
                UpdatePath(ref navAgentContext);
            }

            ProcessMove(ref navAgentContext);
        }

        private void ProcessMove<T>(ref T navAgentContext) where T: INavAgentContext, IAgentProcessorContext
        {
            _navAgentProcessor.ProcessNavPath(ref navAgentContext);
        }

        private bool UpdatePath<T>(ref T agentContext) where T : INavAgentContext, IAgentProcessorContext
        {
            agentContext.IsPathRebuildRequired = false;

            // Сбрасываем предыдущий маршрут.
            agentContext.ReferencePointsCount = 0;
            agentContext.ReferencePointIndex = 0;

            if (!_navAgentProcessor.TryBuildPath(agentContext.CurrentPosition, agentContext.DestinationPoint, ref agentContext))
                return false;

            return agentContext.ReferencePointsCount > 0;

        }
    }
}
