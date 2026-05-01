using System;
using System.Collections.Generic;
using EsportsManager.Domain.Save;

namespace EsportsManager.Domain.Management
{
    public sealed class CompetitionQueryService
    {
        public CompetitionRoundState GetRoundByNumber(CompetitionState competition, int roundNumber)
        {
            if (competition == null) throw new ArgumentNullException(nameof(competition));

            foreach (CompetitionRoundState round in competition.Schedule)
            {
                if (round.RoundNumber == roundNumber)
                {
                    return round;
                }
            }

            return null;
        }

        public IReadOnlyList<CompetitionSeriesState> GetUnresolvedSeriesForRound(CompetitionState competition, int roundNumber)
        {
            if (competition == null) throw new ArgumentNullException(nameof(competition));

            CompetitionRoundState round = GetRoundByNumber(competition, roundNumber);
            if (round == null)
            {
                return Array.Empty<CompetitionSeriesState>();
            }

            var unresolved = new List<CompetitionSeriesState>();
            foreach (CompetitionSeriesState series in round.Series)
            {
                if (!series.Resolved)
                {
                    unresolved.Add(series);
                }
            }

            return unresolved;
        }

        public IReadOnlyList<CompetitionSeriesState> GetSeriesForOrganizationInRound(
            CompetitionState competition,
            int roundNumber,
            string organizationId)
        {
            if (competition == null) throw new ArgumentNullException(nameof(competition));
            if (string.IsNullOrWhiteSpace(organizationId)) throw new ArgumentException("Organization ID is required.", nameof(organizationId));

            CompetitionRoundState round = GetRoundByNumber(competition, roundNumber);
            if (round == null)
            {
                return Array.Empty<CompetitionSeriesState>();
            }

            var results = new List<CompetitionSeriesState>();
            foreach (CompetitionSeriesState series in round.Series)
            {
                if (string.Equals(series.OrganizationAId, organizationId, StringComparison.Ordinal)
                    || string.Equals(series.OrganizationBId, organizationId, StringComparison.Ordinal))
                {
                    results.Add(series);
                }
            }

            return results;
        }

        public (CompetitionRoundState round, CompetitionSeriesState series)? GetNextScheduledSeries(
            CompetitionState competition,
            int currentDay)
        {
            if (competition == null) throw new ArgumentNullException(nameof(competition));

            CompetitionRoundState bestRound = null;
            CompetitionSeriesState bestSeries = null;
            int bestScheduledDay = int.MaxValue;
            int bestRoundNumber = int.MaxValue;

            foreach (CompetitionRoundState round in competition.Schedule)
            {
                foreach (CompetitionSeriesState series in round.Series)
                {
                    if (series.Resolved)
                    {
                        continue;
                    }

                    int day = series.ScheduledDay;
                    if (day < currentDay)
                    {
                        continue;
                    }

                    if (day < bestScheduledDay)
                    {
                        bestScheduledDay = day;
                        bestRoundNumber = round.RoundNumber;
                        bestRound = round;
                        bestSeries = series;
                        continue;
                    }

                    if (day == bestScheduledDay)
                    {
                        if (round.RoundNumber < bestRoundNumber)
                        {
                            bestRoundNumber = round.RoundNumber;
                            bestRound = round;
                            bestSeries = series;
                        }
                    }
                }
            }

            if (bestRound == null || bestSeries == null)
            {
                return null;
            }

            return (bestRound, bestSeries);
        }

        public CompetitionRoundState GetNextScheduledRound(CompetitionState competition, int currentDay)
        {
            if (competition == null) throw new ArgumentNullException(nameof(competition));

            (CompetitionRoundState round, CompetitionSeriesState series)? next = GetNextScheduledSeries(competition, currentDay);
            return next?.round;
        }

        public bool IsCompetitionFinished(CompetitionState competition)
        {
            if (competition == null) throw new ArgumentNullException(nameof(competition));

            foreach (CompetitionRoundState round in competition.Schedule)
            {
                foreach (CompetitionSeriesState series in round.Series)
                {
                    if (!series.Resolved)
                    {
                        return false;
                    }
                }
            }

            return true;
        }
    }
}

