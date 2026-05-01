using System;
using System.Collections.Generic;
using System.Linq;
using EsportsManager.Domain.Save;

namespace EsportsManager.Domain.Management
{
    public sealed class StandingsCalculator
    {
        private const string SeriesWinsKey = "series_wins";
        private const string GameDifferentialKey = "game_differential";
        private const string TotalGameWinsKey = "total_game_wins";

        public CompetitionStandings Calculate(CompetitionState competition)
        {
            if (competition == null) throw new ArgumentNullException(nameof(competition));

            var statsByOrgId = new Dictionary<string, MutableStats>(StringComparer.Ordinal);
            foreach (string orgId in competition.ParticipantOrganizationIds)
            {
                statsByOrgId[orgId] = new MutableStats(orgId);
            }

            foreach (CompetitionRoundState round in competition.Schedule)
            foreach (CompetitionSeriesState series in round.Series)
            {
                if (!series.Resolved)
                {
                    continue;
                }

                if (series.Result == null)
                {
                    throw new ArgumentException("Resolved series must have a non-null result.");
                }

                SeriesResultState result = series.Result;

                if (!statsByOrgId.TryGetValue(result.WinnerOrganizationId, out MutableStats winner))
                {
                    throw new ArgumentException($"Standings missing winner organization '{result.WinnerOrganizationId}'.");
                }

                if (!statsByOrgId.TryGetValue(result.LoserOrganizationId, out MutableStats loser))
                {
                    throw new ArgumentException($"Standings missing loser organization '{result.LoserOrganizationId}'.");
                }

                winner.SeriesWins += 1;
                loser.SeriesLosses += 1;

                if (!statsByOrgId.TryGetValue(result.OrganizationAId, out MutableStats orgA))
                {
                    throw new ArgumentException($"Standings missing organization '{result.OrganizationAId}'.");
                }

                if (!statsByOrgId.TryGetValue(result.OrganizationBId, out MutableStats orgB))
                {
                    throw new ArgumentException($"Standings missing organization '{result.OrganizationBId}'.");
                }

                orgA.GameWins += result.OrganizationAGameWins;
                orgA.GameLosses += result.OrganizationBGameWins;

                orgB.GameWins += result.OrganizationBGameWins;
                orgB.GameLosses += result.OrganizationAGameWins;
            }

            var entries = statsByOrgId.Values
                .Select(s => new StandingEntry(s.OrganizationId, s.SeriesWins, s.SeriesLosses, s.GameWins, s.GameLosses))
                .ToList();

            entries.Sort((a, b) => CompareEntries(competition.TiebreakOrder, a, b));

            return new CompetitionStandings(competition.Id, entries);
        }

        private static int CompareEntries(IReadOnlyList<string> tiebreakOrder, StandingEntry a, StandingEntry b)
        {
            foreach (string key in tiebreakOrder ?? Array.Empty<string>())
            {
                if (string.Equals(key, SeriesWinsKey, StringComparison.Ordinal))
                {
                    int c = b.SeriesWins.CompareTo(a.SeriesWins);
                    if (c != 0) return c;
                    continue;
                }

                if (string.Equals(key, GameDifferentialKey, StringComparison.Ordinal))
                {
                    int c = b.GameDifferential.CompareTo(a.GameDifferential);
                    if (c != 0) return c;
                    continue;
                }

                if (string.Equals(key, TotalGameWinsKey, StringComparison.Ordinal))
                {
                    int c = b.GameWins.CompareTo(a.GameWins);
                    if (c != 0) return c;
                    continue;
                }
            }

            return string.Compare(a.OrganizationId, b.OrganizationId, StringComparison.Ordinal);
        }

        private sealed class MutableStats
        {
            public MutableStats(string organizationId)
            {
                OrganizationId = organizationId;
            }

            public string OrganizationId { get; }
            public int SeriesWins { get; set; }
            public int SeriesLosses { get; set; }
            public int GameWins { get; set; }
            public int GameLosses { get; set; }
        }
    }
}

