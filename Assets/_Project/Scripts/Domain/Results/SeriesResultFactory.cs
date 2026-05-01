using System;
using System.Collections.Generic;
using System.Linq;
using EsportsManager.Domain.Save;

namespace EsportsManager.Domain.Results
{
    public static class SeriesResultFactory
    {
        public static SeriesResultState CreateValidated(
            string scheduledOrganizationAId,
            string scheduledOrganizationBId,
            int competitionBestOf,
            ISet<string> existingOrganizationIds,
            ISet<string> existingPlayerIds,
            ISet<string> existingHeroIds,
            string winnerOrganizationId,
            string loserOrganizationId,
            int organizationAGameWins,
            int organizationBGameWins,
            IEnumerable<GameResultState> gameResults)
        {
            var result = new SeriesResultState(
                organizationAId: scheduledOrganizationAId,
                organizationBId: scheduledOrganizationBId,
                winnerOrganizationId: winnerOrganizationId,
                loserOrganizationId: loserOrganizationId,
                organizationAGameWins: organizationAGameWins,
                organizationBGameWins: organizationBGameWins,
                bestOf: competitionBestOf,
                gameResults: gameResults);

            IReadOnlyList<string> errors = SeriesResultValidator.Validate(
                result,
                scheduledOrganizationAId,
                scheduledOrganizationBId,
                competitionBestOf,
                existingOrganizationIds,
                existingPlayerIds,
                existingHeroIds);

            if (errors.Count > 0)
            {
                throw new ArgumentException("Invalid series result:\n" + string.Join("\n", errors));
            }

            return result;
        }

        public static SeriesResultState EnsureValidOrThrow(
            SeriesResultState result,
            string scheduledOrganizationAId,
            string scheduledOrganizationBId,
            int competitionBestOf,
            ISet<string> existingOrganizationIds,
            ISet<string> existingPlayerIds,
            ISet<string> existingHeroIds)
        {
            IReadOnlyList<string> errors = SeriesResultValidator.Validate(
                result,
                scheduledOrganizationAId,
                scheduledOrganizationBId,
                competitionBestOf,
                existingOrganizationIds,
                existingPlayerIds,
                existingHeroIds);

            if (errors.Count > 0)
            {
                throw new ArgumentException("Invalid series result:\n" + string.Join("\n", errors));
            }

            return result;
        }
    }
}

