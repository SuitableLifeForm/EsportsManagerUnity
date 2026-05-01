using System;
using System.Collections.Generic;
using System.Linq;
using EsportsManager.Domain.Content;
using EsportsManager.Domain.Match;
using EsportsManager.Domain.Save;

namespace EsportsManager.Domain.Management
{
    public sealed class CompetitionRoundResolver
    {
        private readonly SeriesSimulator seriesSimulator;
        private readonly CompetitionResultApplier resultApplier;

        public CompetitionRoundResolver(SeriesSimulator seriesSimulator, CompetitionResultApplier resultApplier)
        {
            this.seriesSimulator = seriesSimulator ?? throw new ArgumentNullException(nameof(seriesSimulator));
            this.resultApplier = resultApplier ?? throw new ArgumentNullException(nameof(resultApplier));
        }

        public CompetitionState ResolveRoundAiOnly(
            CompetitionState competition,
            int roundNumber,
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

            CompetitionRoundState targetRound = competition.Schedule.FirstOrDefault(r => r.RoundNumber == roundNumber);
            if (targetRound == null)
            {
                throw new ArgumentException($"Round {roundNumber} does not exist.");
            }

            // Iterate the ORIGINAL round series list, but carry forward updated competition after each apply.
            IReadOnlyList<CompetitionSeriesState> seriesToProcess = targetRound.Series;
            CompetitionState current = competition;

            foreach (CompetitionSeriesState series in seriesToProcess)
            {
                if (series.Resolved)
                {
                    continue;
                }

                if (!playersByOrganizationId.TryGetValue(series.OrganizationAId, out IReadOnlyList<PlayerState> orgAPlayers))
                {
                    throw new ArgumentException($"Missing players list for organization '{series.OrganizationAId}'.");
                }

                if (!playersByOrganizationId.TryGetValue(series.OrganizationBId, out IReadOnlyList<PlayerState> orgBPlayers))
                {
                    throw new ArgumentException($"Missing players list for organization '{series.OrganizationBId}'.");
                }

                var request = new SeriesSimulationRequest(
                    competitionId: competition.Id,
                    roundNumber: roundNumber,
                    baseSeed: baseSeed,
                    organizationAId: series.OrganizationAId,
                    organizationBId: series.OrganizationBId,
                    bestOf: competition.BestOf,
                    organizationAPlayers: orgAPlayers,
                    organizationBPlayers: orgBPlayers,
                    availableHeroes: availableHeroes,
                    playersById: playersById,
                    heroesById: heroesById,
                    existingOrganizationIds: existingOrganizationIds,
                    existingPlayerIds: existingPlayerIds,
                    existingHeroIds: existingHeroIds);

                SeriesResultState result = seriesSimulator.SimulateAiOnlySeries(request);

                current = resultApplier.ApplySeriesResult(
                    current,
                    roundNumber: roundNumber,
                    organizationAId: series.OrganizationAId,
                    organizationBId: series.OrganizationBId,
                    result: result);
            }

            return current;
        }
    }
}

