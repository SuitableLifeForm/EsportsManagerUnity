using System;
using System.Collections.Generic;
using System.Linq;
using EsportsManager.Domain.Common;
using EsportsManager.Domain.Generation;
using EsportsManager.Domain.Management;
using EsportsManager.Domain.Save;
using EsportsManager.Domain.Validation;
using EsportsManager.Infrastructure.ContentLoading;

namespace EsportsManager.Application.Bootstrap
{
    public sealed class NewCareerBootstrapper
    {
        private const int PlayersPerOrganization = 3;

        public NewCareerBootstrapResult Bootstrap(NewCareerConfig config, PrototypeContentSet prototypeContent)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            if (prototypeContent == null)
            {
                throw new ArgumentNullException(nameof(prototypeContent));
            }

            IReadOnlyList<OrganizationState> generatedOrganizations =
                new OrganizationStateGenerator().Generate(config, prototypeContent.Organizations);
            IReadOnlyList<PlayerState> generatedPlayers =
                new PlayerStateGenerator().Generate(config, prototypeContent.Players);
            IReadOnlyList<PlayerState> comfortPlayers =
                new PlayerHeroComfortGenerator().Apply(config, generatedPlayers, prototypeContent.Heroes);

            var organizations = generatedOrganizations
                .OrderBy(o => o.Id, StringComparer.Ordinal)
                .ToList();
            var players = comfortPlayers
                .OrderBy(p => p.Id, StringComparer.Ordinal)
                .ToList();

            int rosterSeed = DeterministicRandom.DeriveSeed(config.Seed, "new_career_roster_assignment");
            var rng = new DeterministicRandom.Rng(rosterSeed);
            DeterministicRandom.ShuffleInPlace(players, rng);

            var slotEntriesByOrganization = new List<KeyValuePair<string, IEnumerable<KeyValuePair<string, RosterSlotState>>>>();

            int playerIndex = 0;
            foreach (var organization in organizations)
            {
                int assignedCount = Math.Min(PlayersPerOrganization, players.Count - playerIndex);
                if (assignedCount <= 0)
                {
                    slotEntriesByOrganization.Add(
                        new KeyValuePair<string, IEnumerable<KeyValuePair<string, RosterSlotState>>>(
                            organization.Id,
                            Array.Empty<KeyValuePair<string, RosterSlotState>>()));
                    continue;
                }

                var entries = new List<KeyValuePair<string, RosterSlotState>>(assignedCount);
                for (int i = 0; i < assignedCount; i++)
                {
                    string playerId = players[playerIndex].Id;
                    entries.Add(new KeyValuePair<string, RosterSlotState>(playerId, new RosterSlotState("")));
                    playerIndex++;
                }

                slotEntriesByOrganization.Add(
                    new KeyValuePair<string, IEnumerable<KeyValuePair<string, RosterSlotState>>>(organization.Id, entries));
            }

            var freeAgentIds = new List<string>();
            for (int i = playerIndex; i < players.Count; i++)
            {
                freeAgentIds.Add(players[i].Id);
            }

            var roster = new RosterState(slotEntriesByOrganization, freeAgentIds);
            CompetitionState prototypeLeague = new LeagueGenerator().GeneratePrototypeLeague(generatedOrganizations);

            SaveWorld world = new WorldGenerator().Generate(
                config,
                prototypeContent.Heroes,
                comfortPlayers,
                generatedOrganizations,
                roster,
                new[] { prototypeLeague });

            WorldValidationResult validation = new WorldValidator().Validate(world);

            return new NewCareerBootstrapResult(world, validation);
        }
    }
}

