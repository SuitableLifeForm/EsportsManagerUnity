using System;
using System.Collections.Generic;
using System.Linq;
using EsportsManager.Domain.Save;

namespace EsportsManager.Domain.Management
{
    public sealed class LeagueGenerator
    {
        public CompetitionState GeneratePrototypeLeague(IEnumerable<OrganizationState> organizations)
        {
            if (organizations == null)
            {
                throw new ArgumentNullException(nameof(organizations));
            }

            List<string> participantIds = organizations
                .Select(o => o.Id)
                .OrderBy(id => id, StringComparer.Ordinal)
                .ToList();

            if (participantIds.Count == 0)
            {
                throw new InvalidOperationException("Prototype league requires at least one organization.");
            }

            if (participantIds.Count % 2 != 0)
            {
                throw new InvalidOperationException("League generation requires an even number of participants.");
            }

            int totalRounds = participantIds.Count - 1;
            IReadOnlyList<CompetitionRoundState> schedule = GenerateCircleRotationSchedule(participantIds, totalRounds);

            return new CompetitionState(
                id: "prototype_league_01",
                name: "Prototype League",
                seasonId: "season_01",
                competitionType: "league",
                formatId: "single_round_robin",
                bestOf: 3,
                resolutionType: "table_champion",
                tiebreakOrder: new[]
                {
                    "series_wins",
                    "game_differential",
                    "head_to_head",
                    "total_game_wins",
                },
                participantOrganizationIds: participantIds,
                totalRounds: totalRounds,
                schedule: schedule);
        }

        private static IReadOnlyList<CompetitionRoundState> GenerateCircleRotationSchedule(
            IReadOnlyList<string> participantIds,
            int totalRounds)
        {
            var schedule = new List<CompetitionRoundState>(totalRounds);
            var temp = participantIds.ToList();
            int numTeams = temp.Count;

            for (int i = 0; i < totalRounds; i++)
            {
                int roundNumber = i + 1;
                int scheduledDay = roundNumber * 2;

                var series = new List<CompetitionSeriesState>(numTeams / 2);
                int pairCount = numTeams / 2;

                for (int j = 0; j < pairCount; j++)
                {
                    series.Add(new CompetitionSeriesState(
                        scheduledDay: scheduledDay,
                        organizationAId: temp[j],
                        organizationBId: temp[numTeams - 1 - j],
                        resolved: false,
                        result: null));
                }

                schedule.Add(new CompetitionRoundState(roundNumber, series));

                string last = temp[numTeams - 1];
                temp.RemoveAt(numTeams - 1);
                temp.Insert(1, last);
            }

            return schedule;
        }
    }
}

