using System.Collections.Generic;
using System.Linq;
using EsportsManager.Domain.Management;
using EsportsManager.Domain.Save;
using NUnit.Framework;

namespace EsportsManager.Tests
{
    public sealed class CompetitionResultApplierTests
    {
        [Test]
        public void ApplySeriesResult_AppliesResultToTargetSeriesAndMarksResolved()
        {
            CompetitionState competition = CreateCompetition();
            SeriesResultState seriesResult = CreateSeriesResult("org_a", "org_b");

            CompetitionState updated = new CompetitionResultApplier().ApplySeriesResult(
                competition,
                roundNumber: 1,
                organizationAId: "org_a",
                organizationBId: "org_b",
                result: seriesResult);

            CompetitionSeriesState updatedSeries = updated.Schedule[0].Series[0];
            Assert.That(updatedSeries.Resolved, Is.True);
            Assert.That(updatedSeries.Result, Is.SameAs(seriesResult));

            // Original unchanged
            CompetitionSeriesState originalSeries = competition.Schedule[0].Series[0];
            Assert.That(originalSeries.Resolved, Is.False);
            Assert.That(originalSeries.Result, Is.Null);
        }

        [Test]
        public void ApplySeriesResult_PreservesNonTargetRoundsAndSeries()
        {
            CompetitionState competition = CreateCompetition();
            SeriesResultState seriesResult = CreateSeriesResult("org_a", "org_b");

            CompetitionState updated = new CompetitionResultApplier().ApplySeriesResult(
                competition,
                roundNumber: 1,
                organizationAId: "org_a",
                organizationBId: "org_b",
                result: seriesResult);

            // Round 2 unchanged by reference
            Assert.That(updated.Schedule[1], Is.SameAs(competition.Schedule[1]));
            Assert.That(updated.Schedule[1].Series[0], Is.SameAs(competition.Schedule[1].Series[0]));
        }

        [Test]
        public void ApplySeriesResult_RejectsMissingRound()
        {
            CompetitionState competition = CreateCompetition();
            SeriesResultState seriesResult = CreateSeriesResult("org_a", "org_b");

            Assert.That(
                () => new CompetitionResultApplier().ApplySeriesResult(
                    competition,
                    roundNumber: 99,
                    organizationAId: "org_a",
                    organizationBId: "org_b",
                    result: seriesResult),
                Throws.ArgumentException);
        }

        [Test]
        public void ApplySeriesResult_RejectsMissingSeries()
        {
            CompetitionState competition = CreateCompetition();
            SeriesResultState seriesResult = CreateSeriesResult("org_a", "org_b");

            Assert.That(
                () => new CompetitionResultApplier().ApplySeriesResult(
                    competition,
                    roundNumber: 1,
                    organizationAId: "org_x",
                    organizationBId: "org_y",
                    result: seriesResult),
                Throws.ArgumentException);
        }

        [Test]
        public void ApplySeriesResult_RejectsAlreadyResolvedSeries()
        {
            SeriesResultState existingResult = CreateSeriesResult("org_a", "org_b");
            CompetitionState competition = CreateCompetition(targetResolved: true, existingResult: existingResult);
            SeriesResultState newResult = CreateSeriesResult("org_a", "org_b");

            Assert.That(
                () => new CompetitionResultApplier().ApplySeriesResult(
                    competition,
                    roundNumber: 1,
                    organizationAId: "org_a",
                    organizationBId: "org_b",
                    result: newResult),
                Throws.ArgumentException);
        }

        [Test]
        public void ApplySeriesResult_RejectsResultOrganizationsMismatch()
        {
            CompetitionState competition = CreateCompetition();
            SeriesResultState seriesResult = CreateSeriesResult("org_b", "org_a"); // reversed

            Assert.That(
                () => new CompetitionResultApplier().ApplySeriesResult(
                    competition,
                    roundNumber: 1,
                    organizationAId: "org_a",
                    organizationBId: "org_b",
                    result: seriesResult),
                Throws.ArgumentException);
        }

        [Test]
        public void ApplySeriesResult_ReversedOrganizationsDoNotMatchScheduledSeries()
        {
            CompetitionState competition = CreateCompetition();
            SeriesResultState seriesResult = CreateSeriesResult("org_b", "org_a");

            Assert.That(
                () => new CompetitionResultApplier().ApplySeriesResult(
                    competition,
                    roundNumber: 1,
                    organizationAId: "org_b",
                    organizationBId: "org_a",
                    result: seriesResult),
                Throws.ArgumentException);
        }

        private static CompetitionState CreateCompetition(bool targetResolved = false, SeriesResultState existingResult = null)
        {
            var round1Series = new[]
            {
                new CompetitionSeriesState(scheduledDay: 2, "org_a", "org_b", resolved: targetResolved, result: existingResult),
                new CompetitionSeriesState(scheduledDay: 2, "org_c", "org_d", resolved: false, result: null),
            };
            var round2Series = new[]
            {
                new CompetitionSeriesState(scheduledDay: 4, "org_a", "org_c", resolved: false, result: null),
            };

            var schedule = new[]
            {
                new CompetitionRoundState(1, series: round1Series),
                new CompetitionRoundState(2, series: round2Series),
            };

            return new CompetitionState(
                id: "comp_001",
                name: "Test League",
                seasonId: "season_001",
                competitionType: "league",
                formatId: "rr",
                bestOf: 3,
                resolutionType: "series",
                tiebreakOrder: new[] { "wins" },
                participantOrganizationIds: new[] { "org_a", "org_b", "org_c", "org_d" },
                totalRounds: 2,
                schedule: schedule);
        }

        private static SeriesResultState CreateSeriesResult(string orgA, string orgB)
        {
            return new SeriesResultState(
                organizationAId: orgA,
                organizationBId: orgB,
                winnerOrganizationId: orgA,
                loserOrganizationId: orgB,
                organizationAGameWins: 2,
                organizationBGameWins: 0,
                bestOf: 3,
                gameResults: new List<GameResultState>());
        }
    }
}

