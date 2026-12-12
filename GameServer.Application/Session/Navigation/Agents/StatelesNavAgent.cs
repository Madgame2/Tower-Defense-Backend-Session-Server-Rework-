using GameServer.Application.Session.Navigation.Agents.Context;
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
    public class StatelessNavAgent : StatelessNavAgentBase<NavAgentContext>
    {
        private readonly NavigatioAgentProcessor _navAgentProcessor;

        public StatelessNavAgent(NavigatioAgentProcessor navAgentProcessor)
        {
            _navAgentProcessor = navAgentProcessor;
        }

        public override void SetDestenitionPoint(ref NavAgentContext agentContext, Vector3 destinationPoint)
        {
            agentContext.DestinationPoint = destinationPoint;
            agentContext.IsPathRebuildRequired = true;
        }

        public override void Update(ref NavAgentContext navAgentContext)
        {
            if (navAgentContext.PathBuildTask is not null)
            {
                if (!TryCompletePathBuild(ref navAgentContext))
                    return;
            }

            if (navAgentContext.IsPathRebuildRequired)
            {
                UpdatePath(ref navAgentContext);
                return;
            }

            if (navAgentContext.NavigationPath is null)
                return;

            ProcessMove(ref navAgentContext);
        }

        private void ProcessMove(ref NavAgentContext navAgentContext)
        {
            _navAgentProcessor.ProcessNavPath(ref navAgentContext);
        }

        private void UpdatePath(ref NavAgentContext agentContext)
        {
            agentContext.IsPathRebuildRequired = false;
            agentContext.PathBuildDestination = agentContext.DestinationPoint;

            agentContext.ResetPath();

            agentContext.PathBuildTask = _navAgentProcessor.TryBuildPath(
                agentContext.CurrentPosition,
                agentContext.DestinationPoint,
                agentContext);
        }

        private bool TryCompletePathBuild(ref NavAgentContext agentContext)
        {
            Task<NavAgentContext> buildTask = agentContext.PathBuildTask!;

            if (!buildTask.IsCompleted)
                return false;

            agentContext.PathBuildTask = null;

            NavAgentContext buildedContext = buildTask.GetAwaiter().GetResult();

            // Не применяем устаревший маршрут.
            if (agentContext.IsPathRebuildRequired ||
                agentContext.DestinationPoint != agentContext.PathBuildDestination)
            {
                agentContext.IsPathRebuildRequired = true;
                return true;
            }

            agentContext.NavigationPath = buildedContext.NavigationPath;
            agentContext.CurrentNavTilePathIndex = buildedContext.CurrentNavTilePathIndex;
            agentContext.ReferencePointIndex = buildedContext.ReferencePointIndex;

            return true;
        }
    }
}
