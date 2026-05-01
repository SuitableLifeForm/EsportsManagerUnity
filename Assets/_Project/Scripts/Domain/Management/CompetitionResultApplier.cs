using System;
using System.Collections.Generic;
using System.Linq;
using EsportsManager.Domain.Save;

namespace EsportsManager.Domain.Management
{
    public sealed class CompetitionResultApplier
    {
        public CompetitionState ApplySeriesResult(
            CompetitionState competition,
            int roundNumber,
            string organizationAId,
            string organizationBId,
            SeriesResultState result)
        {
            if (competition == null) throw new ArgumentNullException(nameof(competition));
            if (result == null) throw new ArgumentNullException(nameof(result));

            if (string.IsNullOrWhiteSpace(organizationAId) || string.IsNullOrWhiteSpace(organizationBId))
            {
                throw new ArgumentException("Series organization IDs are required.");
            }

            CompetitionRoundState targetRound = competition.Schedule.FirstOrDefault(r => r.RoundNumber == roundNumber);
            if (targetRound == null)
            {
                throw new ArgumentException($"Round {roundNumber} does not exist.");
            }

            CompetitionSeriesState targetSeries = targetRound.Series.FirstOrDefault(s =>
                string.Equals(s.OrganizationAId, organizationAId, StringComparison.Ordinal)
                && string.Equals(s.OrganizationBId, organizationBId, StringComparison.Ordinal));

            if (targetSeries == null)
            {
                throw new ArgumentException("Target series does not exist.");
            }

            if (targetSeries.Resolved)
            {
                throw new ArgumentException("Target series is already resolved.");
            }

            if (!string.Equals(result.OrganizationAId, targetSeries.OrganizationAId, StringComparison.Ordinal)
                || !string.Equals(result.OrganizationBId, targetSeries.OrganizationBId, StringComparison.Ordinal))
            {
                throw new ArgumentException("Result organizations must match the scheduled series organizations.");
            }

            var updatedSeries = new CompetitionSeriesState(
                scheduledDay: targetSeries.ScheduledDay,
                organizationAId: targetSeries.OrganizationAId,
                organizationBId: targetSeries.OrganizationBId,
                resolved: true,
                result: result);

            var updatedRoundSeries = targetRound.Series
                .Select(s => ReferenceEquals(s, targetSeries) ? updatedSeries : s)
                .ToList();

            var updatedRound = new CompetitionRoundState(targetRound.RoundNumber, updatedRoundSeries);

            var updatedSchedule = competition.Schedule
                .Select(r => ReferenceEquals(r, targetRound) ? updatedRound : r)
                .ToList();

            return new CompetitionState(
                id: competition.Id,
                name: competition.Name,
                seasonId: competition.SeasonId,
                competitionType: competition.CompetitionType,
                formatId: competition.FormatId,
                bestOf: competition.BestOf,
                resolutionType: competition.ResolutionType,
                tiebreakOrder: competition.TiebreakOrder,
                participantOrganizationIds: competition.ParticipantOrganizationIds,
                totalRounds: competition.TotalRounds,
                schedule: updatedSchedule);
        }
    }
}

