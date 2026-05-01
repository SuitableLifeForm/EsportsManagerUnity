using System;
using System.Collections.Generic;
using EsportsManager.Domain.Content;
using EsportsManager.Domain.Match;
using EsportsManager.Domain.Save;

namespace EsportsManager.Domain.Management
{
    public sealed class CompetitionProgressionService
    {
        private readonly CompetitionQueryService queryService;
        private readonly CompetitionRoundResolver roundResolver;
        private readonly StandingsCalculator standingsCalculator;

        public CompetitionProgressionService(
            CompetitionQueryService queryService,
            CompetitionRoundResolver roundResolver,
            StandingsCalculator standingsCalculator)
        {
            this.queryService = queryService ?? throw new ArgumentNullException(nameof(queryService));
            this.roundResolver = roundResolver ?? throw new ArgumentNullException(nameof(roundResolver));
            this.standingsCalculator = standingsCalculator ?? throw new ArgumentNullException(nameof(standingsCalculator));
        }

        public CompetitionProgressionResult ResolveNextScheduledRoundAiOnly(
            CompetitionState competition,
            int currentDay,
            int baseSeed,
            IReadOnlyDictionary<string, IReadOnlyList<PlayerState>> playersByOrganizationId,
            IReadOnlyList<HeroDefinition> availableHeroes,
            IReadOnlyDictionary<string, PlayerState> playersById,
            IReadOnlyDictionary<string, HeroDefinition> heroesById,
            ISet<string> existingOrganizationIds,
            ISet<string> existingPlayerIds,
            ISet<string> existingHeroIds)
        {
            if (competition == null) throw new ArgumentNullException(nameof(competition));
            if (playersByOrganizationId == null) throw new ArgumentNullException(nameof(playersByOrganizationId));
            if (availableHeroes == null) throw new ArgumentNullException(nameof(availableHeroes));
            if (playersById == null) throw new ArgumentNullException(nameof(playersById));
            if (heroesById == null) throw new ArgumentNullException(nameof(heroesById));
            if (existingOrganizationIds == null) throw new ArgumentNullException(nameof(existingOrganizationIds));
            if (existingPlayerIds == null) throw new ArgumentNullException(nameof(existingPlayerIds));
            if (existingHeroIds == null) throw new ArgumentNullException(nameof(existingHeroIds));

            CompetitionRoundState nextRound = queryService.GetNextScheduledRound(competition, currentDay);
            if (nextRound == null)
            {
                CompetitionStandings standings = standingsCalculator.Calculate(competition);
                bool finished = queryService.IsCompetitionFinished(competition);
                return new CompetitionProgressionResult(
                    updatedCompetition: competition,
                    standings: standings,
                    resolvedRoundNumber: null,
                    isCompetitionFinished: finished);
            }

            CompetitionState updated = roundResolver.ResolveRoundAiOnly(
                competition,
                roundNumber: nextRound.RoundNumber,
                baseSeed: baseSeed,
                playersByOrganizationId: playersByOrganizationId,
                availableHeroes: availableHeroes,
                playersById: playersById,
                heroesById: heroesById,
                existingOrganizationIds: existingOrganizationIds,
                existingPlayerIds: existingPlayerIds,
                existingHeroIds: existingHeroIds);

            CompetitionStandings updatedStandings = standingsCalculator.Calculate(updated);
            bool isUpdatedFinished = queryService.IsCompetitionFinished(updated);

            return new CompetitionProgressionResult(
                updatedCompetition: updated,
                standings: updatedStandings,
                resolvedRoundNumber: nextRound.RoundNumber,
                isCompetitionFinished: isUpdatedFinished);
        }
    }
}

