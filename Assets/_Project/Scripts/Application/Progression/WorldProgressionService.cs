using System;
using System.Collections.Generic;
using System.Linq;
using EsportsManager.Domain.Content;
using EsportsManager.Domain.Management;
using EsportsManager.Domain.Save;

namespace EsportsManager.Application.Progression
{
    public sealed class WorldProgressionService
    {
        private readonly CompetitionProgressionService competitionProgressionService;

        public WorldProgressionService(CompetitionProgressionService competitionProgressionService)
        {
            this.competitionProgressionService = competitionProgressionService
                ?? throw new ArgumentNullException(nameof(competitionProgressionService));
        }

        public WorldProgressionResult ResolveNextCompetitionRoundAiOnly(
            SaveWorld world,
            string competitionId,
            int currentDay,
            int baseSeed)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            if (string.IsNullOrWhiteSpace(competitionId))
            {
                throw new ArgumentException("Competition ID is required.", nameof(competitionId));
            }

            if (!world.CompetitionsById.TryGetValue(competitionId, out CompetitionState competition))
            {
                throw new ArgumentException($"Competition '{competitionId}' does not exist.", nameof(competitionId));
            }

            IReadOnlyDictionary<string, PlayerState> playersById = world.PlayersById;
            IReadOnlyList<HeroDefinition> availableHeroes = world.HeroCatalog.Heroes;
            IReadOnlyDictionary<string, HeroDefinition> heroesById = world.HeroCatalog.HeroesById;

            var existingOrganizationIds = new HashSet<string>(world.OrganizationsById.Keys, StringComparer.Ordinal);
            var existingPlayerIds = new HashSet<string>(playersById.Keys, StringComparer.Ordinal);
            var existingHeroIds = new HashSet<string>(heroesById.Keys, StringComparer.Ordinal);

            var playersByOrganizationId = new Dictionary<string, IReadOnlyList<PlayerState>>(StringComparer.Ordinal);
            foreach (string orgId in competition.ParticipantOrganizationIds)
            {
                if (!world.Roster.SlotsByOrganizationId.TryGetValue(orgId, out IReadOnlyDictionary<string, RosterSlotState> slots))
                {
                    throw new ArgumentException($"Missing roster slots for organization '{orgId}'.");
                }

                var orgPlayers = new List<PlayerState>(slots.Count);
                foreach (string playerId in slots.Keys)
                {
                    if (!playersById.TryGetValue(playerId, out PlayerState player))
                    {
                        throw new ArgumentException($"Roster player '{playerId}' does not exist.");
                    }

                    orgPlayers.Add(player);
                }

                playersByOrganizationId[orgId] = orgPlayers;
            }

            CompetitionProgressionResult progressed = competitionProgressionService.ResolveNextScheduledRoundAiOnly(
                competition,
                currentDay: currentDay,
                baseSeed: baseSeed,
                playersByOrganizationId: playersByOrganizationId,
                availableHeroes: availableHeroes,
                playersById: playersById,
                heroesById: heroesById,
                existingOrganizationIds: existingOrganizationIds,
                existingPlayerIds: existingPlayerIds,
                existingHeroIds: existingHeroIds);

            var updatedCompetitions = world.Competitions
                .Select(c => string.Equals(c.Id, competitionId, StringComparison.Ordinal) ? progressed.UpdatedCompetition : c)
                .ToList();

            SaveWorld updatedWorld = new SaveWorld(
                career: world.Career,
                heroCatalog: world.HeroCatalog,
                players: world.Players,
                organizations: world.Organizations,
                roster: world.Roster,
                competitions: updatedCompetitions);

            return new WorldProgressionResult(
                updatedWorld: updatedWorld,
                updatedCompetition: progressed.UpdatedCompetition,
                standings: progressed.Standings,
                resolvedRoundNumber: progressed.ResolvedRoundNumber,
                isCompetitionFinished: progressed.IsCompetitionFinished);
        }
    }
}

