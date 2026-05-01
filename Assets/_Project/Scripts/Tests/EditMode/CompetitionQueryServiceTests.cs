using System.Collections.Generic;
using EsportsManager.Domain.Management;
using EsportsManager.Domain.Save;
using NUnit.Framework;

namespace EsportsManager.Tests
{
    public sealed class CompetitionQueryServiceTests
    {
        [Test]
        public void GetRoundByNumber_ReturnsNullWhenMissing()
        {
            CompetitionState competition = CreateCompetition();

            CompetitionRoundState round = new CompetitionQueryService().GetRoundByNumber(competition, 999);

            Assert.That(round, Is.Null);
        }

        [Test]
        public void GetRoundByNumber_ReturnsRoundWhenPresent()
        {
            CompetitionState competition = CreateCompetition();

            CompetitionRoundState round = new CompetitionQueryService().GetRoundByNumber(competition, 2);

            Assert.That(round, Is.Not.Null);
            Assert.That(round.RoundNumber, Is.EqualTo(2));
        }

        [Test]
        public void GetUnresolvedSeriesForRound_ReturnsEmptyWhenRoundMissing()
        {
            CompetitionState competition = CreateCompetition();

            IReadOnlyList<CompetitionSeriesState> series = new CompetitionQueryService().GetUnresolvedSeriesForRound(competition, 999);

            Assert.That(series, Is.Empty);
        }

        [Test]
        public void GetUnresolvedSeriesForRound_FiltersOnlyUnresolved()
        {
            CompetitionState competition = CreateCompetition();

            IReadOnlyList<CompetitionSeriesState> unresolved = new CompetitionQueryService().GetUnresolvedSeriesForRound(competition, 1);

            Assert.That(unresolved.Count, Is.EqualTo(1));
            Assert.That(unresolved[0].Resolved, Is.False);
            Assert.That(unresolved[0].OrganizationAId, Is.EqualTo("org_a"));
            Assert.That(unresolved[0].OrganizationBId, Is.EqualTo("org_b"));
        }

        [Test]
        public void GetSeriesForOrganizationInRound_ReturnsEmptyWhenRoundMissing()
        {
            CompetitionState competition = CreateCompetition();

            IReadOnlyList<CompetitionSeriesState> series = new CompetitionQueryService().GetSeriesForOrganizationInRound(
                competition,
                roundNumber: 999,
                organizationId: "org_a");

            Assert.That(series, Is.Empty);
        }

        [Test]
        public void GetSeriesForOrganizationInRound_ReturnsAllSeriesWhereOrgParticipates()
        {
            CompetitionState competition = CreateCompetition();

            IReadOnlyList<CompetitionSeriesState> series = new CompetitionQueryService().GetSeriesForOrganizationInRound(
                competition,
                roundNumber: 1,
                organizationId: "org_c");

            Assert.That(series.Count, Is.EqualTo(1));
            Assert.That(series[0].OrganizationAId, Is.EqualTo("org_c"));
            Assert.That(series[0].OrganizationBId, Is.EqualTo("org_d"));
        }

        [Test]
        public void GetNextScheduledRound_ReturnsNullWhenNoEligibleUnresolvedSeries()
        {
            CompetitionState competition = CreateCompetitionAllResolved();

            CompetitionRoundState round = new CompetitionQueryService().GetNextScheduledRound(competition, currentDay: 1);

            Assert.That(round, Is.Null);
        }

        [Test]
        public void GetNextScheduledRound_UsesEarliestSeriesScheduledDayAcrossRounds()
        {
            CompetitionState competition = CreateCompetitionForNextScheduledSelection();

            CompetitionRoundState next = new CompetitionQueryService().GetNextScheduledRound(competition, currentDay: 1);

            Assert.That(next, Is.Not.Null);
            Assert.That(next.RoundNumber, Is.EqualTo(2));
        }

        [Test]
        public void GetNextScheduledRound_TieBreaksByRoundNumberWhenSameEarliestDay()
        {
            CompetitionState competition = CreateCompetitionForRoundNumberTiebreak();

            CompetitionRoundState next = new CompetitionQueryService().GetNextScheduledRound(competition, currentDay: 1);

            Assert.That(next, Is.Not.Null);
            Assert.That(next.RoundNumber, Is.EqualTo(1));
        }

        [Test]
        public void GetNextScheduledSeries_TieBreaksBySeriesOrderWithinRound()
        {
            CompetitionState competition = CreateCompetitionForSeriesOrderTiebreak();

            var next = new CompetitionQueryService().GetNextScheduledSeries(competition, currentDay: 1);

            Assert.That(next.HasValue, Is.True);
            Assert.That(next.Value.round.RoundNumber, Is.EqualTo(1));
            Assert.That(next.Value.series.OrganizationAId, Is.EqualTo("org_a"));
            Assert.That(next.Value.series.OrganizationBId, Is.EqualTo("org_b"));
        }

        [Test]
        public void IsCompetitionFinished_TrueWhenAllResolved_FalseOtherwise()
        {
            CompetitionState unresolved = CreateCompetition();
            CompetitionState resolved = CreateCompetitionAllResolved();

            Assert.That(new CompetitionQueryService().IsCompetitionFinished(unresolved), Is.False);
            Assert.That(new CompetitionQueryService().IsCompetitionFinished(resolved), Is.True);
        }

        private static CompetitionState CreateCompetition()
        {
            var round1 = new CompetitionRoundState(1, new[]
            {
                new CompetitionSeriesState(scheduledDay: 5, "org_a", "org_b", resolved: false, result: null),
                new CompetitionSeriesState(scheduledDay: 1, "org_c", "org_d", resolved: true, result: null),
            });

            var round2 = new CompetitionRoundState(2, new[]
            {
                new CompetitionSeriesState(scheduledDay: 3, "org_a", "org_c", resolved: true, result: null),
            });

            return new CompetitionState(
                id: "comp_001",
                name: "Test",
                seasonId: "season_001",
                competitionType: "league",
                formatId: "rr",
                bestOf: 3,
                resolutionType: "series",
                tiebreakOrder: new[] { "series_wins" },
                participantOrganizationIds: new[] { "org_a", "org_b", "org_c", "org_d" },
                totalRounds: 2,
                schedule: new[] { round1, round2 });
        }

        private static CompetitionState CreateCompetitionAllResolved()
        {
            var round1 = new CompetitionRoundState(1, new[]
            {
                new CompetitionSeriesState(scheduledDay: 1, "org_a", "org_b", resolved: true, result: null),
            });
            var round2 = new CompetitionRoundState(2, new[]
            {
                new CompetitionSeriesState(scheduledDay: 2, "org_c", "org_d", resolved: true, result: null),
            });

            return new CompetitionState(
                id: "comp_001",
                name: "Test",
                seasonId: "season_001",
                competitionType: "league",
                formatId: "rr",
                bestOf: 3,
                resolutionType: "series",
                tiebreakOrder: new[] { "series_wins" },
                participantOrganizationIds: new[] { "org_a", "org_b", "org_c", "org_d" },
                totalRounds: 2,
                schedule: new[] { round1, round2 });
        }

        private static CompetitionState CreateCompetitionForNextScheduledSelection()
        {
            var round1 = new CompetitionRoundState(1, new[]
            {
                new CompetitionSeriesState(scheduledDay: 10, "org_a", "org_b", resolved: false, result: null),
            });

            var round2 = new CompetitionRoundState(2, new[]
            {
                new CompetitionSeriesState(scheduledDay: 2, "org_c", "org_d", resolved: false, result: null),
            });

            return new CompetitionState(
                id: "comp_001",
                name: "Test",
                seasonId: "season_001",
                competitionType: "league",
                formatId: "rr",
                bestOf: 3,
                resolutionType: "series",
                tiebreakOrder: new[] { "series_wins" },
                participantOrganizationIds: new[] { "org_a", "org_b", "org_c", "org_d" },
                totalRounds: 2,
                schedule: new[] { round1, round2 });
        }

        private static CompetitionState CreateCompetitionForRoundNumberTiebreak()
        {
            var round1 = new CompetitionRoundState(1, new[]
            {
                new CompetitionSeriesState(scheduledDay: 2, "org_a", "org_b", resolved: false, result: null),
            });

            var round2 = new CompetitionRoundState(2, new[]
            {
                new CompetitionSeriesState(scheduledDay: 2, "org_c", "org_d", resolved: false, result: null),
            });

            return new CompetitionState(
                id: "comp_001",
                name: "Test",
                seasonId: "season_001",
                competitionType: "league",
                formatId: "rr",
                bestOf: 3,
                resolutionType: "series",
                tiebreakOrder: new[] { "series_wins" },
                participantOrganizationIds: new[] { "org_a", "org_b", "org_c", "org_d" },
                totalRounds: 2,
                schedule: new[] { round1, round2 });
        }

        private static CompetitionState CreateCompetitionForSeriesOrderTiebreak()
        {
            var round1 = new CompetitionRoundState(1, new[]
            {
                new CompetitionSeriesState(scheduledDay: 2, "org_a", "org_b", resolved: false, result: null),
                new CompetitionSeriesState(scheduledDay: 2, "org_c", "org_d", resolved: false, result: null),
            });

            var round2 = new CompetitionRoundState(2, new[]
            {
                new CompetitionSeriesState(scheduledDay: 3, "org_a", "org_c", resolved: false, result: null),
            });

            return new CompetitionState(
                id: "comp_001",
                name: "Test",
                seasonId: "season_001",
                competitionType: "league",
                formatId: "rr",
                bestOf: 3,
                resolutionType: "series",
                tiebreakOrder: new[] { "series_wins" },
                participantOrganizationIds: new[] { "org_a", "org_b", "org_c", "org_d" },
                totalRounds: 2,
                schedule: new[] { round1, round2 });
        }
    }
}

