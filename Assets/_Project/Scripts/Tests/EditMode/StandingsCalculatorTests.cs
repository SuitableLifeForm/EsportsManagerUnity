using System.Collections.Generic;
using System.Linq;
using EsportsManager.Domain.Management;
using EsportsManager.Domain.Save;
using NUnit.Framework;

namespace EsportsManager.Tests
{
    public sealed class StandingsCalculatorTests
    {
        [Test]
        public void Calculate_CreatesOneEntryPerParticipant()
        {
            CompetitionState competition = CreateCompetition();
            CompetitionStandings standings = new StandingsCalculator().Calculate(competition);

            Assert.That(standings.Entries.Count, Is.EqualTo(competition.ParticipantOrganizationIds.Count));
        }

        [Test]
        public void Calculate_IgnoresUnresolvedSeries()
        {
            CompetitionState competition = CreateCompetition();
            CompetitionStandings standings = new StandingsCalculator().Calculate(competition);

            StandingEntry orgC = standings.Entries.Single(e => e.OrganizationId == "org_c");
            Assert.That(orgC.SeriesWins, Is.EqualTo(0));
            Assert.That(orgC.SeriesLosses, Is.EqualTo(0));
            Assert.That(orgC.GameWins, Is.EqualTo(0));
            Assert.That(orgC.GameLosses, Is.EqualTo(0));
        }

        [Test]
        public void Calculate_AppliesResolvedSeriesToSeriesAndGameCounts()
        {
            CompetitionState competition = CreateCompetition();
            CompetitionStandings standings = new StandingsCalculator().Calculate(competition);

            StandingEntry orgA = standings.Entries.Single(e => e.OrganizationId == "org_a");
            StandingEntry orgB = standings.Entries.Single(e => e.OrganizationId == "org_b");

            Assert.That(orgA.SeriesWins, Is.EqualTo(1));
            Assert.That(orgA.SeriesLosses, Is.EqualTo(0));
            Assert.That(orgA.GameWins, Is.EqualTo(2));
            Assert.That(orgA.GameLosses, Is.EqualTo(1));
            Assert.That(orgA.GameDifferential, Is.EqualTo(1));

            Assert.That(orgB.SeriesWins, Is.EqualTo(0));
            Assert.That(orgB.SeriesLosses, Is.EqualTo(1));
            Assert.That(orgB.GameWins, Is.EqualTo(1));
            Assert.That(orgB.GameLosses, Is.EqualTo(2));
            Assert.That(orgB.GameDifferential, Is.EqualTo(-1));
        }

        [Test]
        public void Calculate_SortsBySeriesWinsThenGameDifferentialThenGameWinsThenOrganizationId()
        {
            // org_a beats org_b 2-1, org_c beats org_b 2-0
            // standings:
            // org_a: series_wins 1, gd +1, game_wins 2
            // org_c: series_wins 1, gd +2, game_wins 2
            // org_b: series_wins 0
            CompetitionState competition = CreateCompetitionWithTwoResolvedSeries();
            CompetitionStandings standings = new StandingsCalculator().Calculate(competition);

            Assert.That(standings.Entries.Select(e => e.OrganizationId).ToList(), Is.EqualTo(new[] { "org_c", "org_a", "org_b" }));
        }

        [Test]
        public void Calculate_DoesNotMutateCompetition()
        {
            CompetitionState competition = CreateCompetition();
            CompetitionRoundState originalRound1 = competition.Schedule[0];
            CompetitionSeriesState originalSeries1 = competition.Schedule[0].Series[0];

            _ = new StandingsCalculator().Calculate(competition);

            Assert.That(competition.Schedule[0], Is.SameAs(originalRound1));
            Assert.That(competition.Schedule[0].Series[0], Is.SameAs(originalSeries1));
        }

        private static CompetitionState CreateCompetition()
        {
            var resolvedResult = new SeriesResultState(
                organizationAId: "org_a",
                organizationBId: "org_b",
                winnerOrganizationId: "org_a",
                loserOrganizationId: "org_b",
                organizationAGameWins: 2,
                organizationBGameWins: 1,
                bestOf: 3,
                gameResults: new List<GameResultState>());

            var round1 = new CompetitionRoundState(
                roundNumber: 1,
                series: new[]
                {
                    new CompetitionSeriesState(scheduledDay: 2, "org_a", "org_b", resolved: true, result: resolvedResult),
                    new CompetitionSeriesState(scheduledDay: 2, "org_c", "org_a", resolved: false, result: null),
                });

            return new CompetitionState(
                id: "comp_001",
                name: "Test",
                seasonId: "season_001",
                competitionType: "league",
                formatId: "rr",
                bestOf: 3,
                resolutionType: "series",
                tiebreakOrder: new[] { "series_wins", "game_differential", "total_game_wins" },
                participantOrganizationIds: new[] { "org_a", "org_b", "org_c" },
                totalRounds: 1,
                schedule: new[] { round1 });
        }

        private static CompetitionState CreateCompetitionWithTwoResolvedSeries()
        {
            var r1 = new SeriesResultState(
                organizationAId: "org_a",
                organizationBId: "org_b",
                winnerOrganizationId: "org_a",
                loserOrganizationId: "org_b",
                organizationAGameWins: 2,
                organizationBGameWins: 1,
                bestOf: 3,
                gameResults: new List<GameResultState>());

            var r2 = new SeriesResultState(
                organizationAId: "org_c",
                organizationBId: "org_b",
                winnerOrganizationId: "org_c",
                loserOrganizationId: "org_b",
                organizationAGameWins: 2,
                organizationBGameWins: 0,
                bestOf: 3,
                gameResults: new List<GameResultState>());

            var round1 = new CompetitionRoundState(
                roundNumber: 1,
                series: new[]
                {
                    new CompetitionSeriesState(scheduledDay: 2, "org_a", "org_b", resolved: true, result: r1),
                    new CompetitionSeriesState(scheduledDay: 2, "org_c", "org_b", resolved: true, result: r2),
                });

            return new CompetitionState(
                id: "comp_001",
                name: "Test",
                seasonId: "season_001",
                competitionType: "league",
                formatId: "rr",
                bestOf: 3,
                resolutionType: "series",
                tiebreakOrder: new[] { "series_wins", "game_differential", "total_game_wins" },
                participantOrganizationIds: new[] { "org_a", "org_b", "org_c" },
                totalRounds: 1,
                schedule: new[] { round1 });
        }
    }
}

