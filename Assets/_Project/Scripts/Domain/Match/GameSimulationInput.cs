using System;
using System.Collections.Generic;
using System.Linq;

namespace EsportsManager.Domain.Match
{
    public sealed class GameSimulationInput
    {
        public GameSimulationInput(
            string organizationAId,
            string organizationBId,
            IEnumerable<AgentSimulationInput> agents,
            int simulationSeed)
        {
            OrganizationAId = organizationAId;
            OrganizationBId = organizationBId;
            Agents = agents?.ToList() ?? throw new ArgumentNullException(nameof(agents));
            SimulationSeed = simulationSeed;
        }

        public string OrganizationAId { get; }
        public string OrganizationBId { get; }
        public IReadOnlyList<AgentSimulationInput> Agents { get; }
        public int SimulationSeed { get; }
    }
}

