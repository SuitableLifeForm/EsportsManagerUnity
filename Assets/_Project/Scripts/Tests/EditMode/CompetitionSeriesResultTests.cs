using System.Collections.Generic;
using System.Linq;
using EsportsManager.Domain.Content;
using EsportsManager.Domain.Management;
using EsportsManager.Domain.Save;
using EsportsManager.Domain.Validation;
using NUnit.Framework;

namespace EsportsManager.Tests
{
    public sealed class CompetitionSeriesResultTests
    {
        [Test]
        public void GeneratedLeagueSeriesAreUnresolvedAndHaveNullResult()
        {
            SaveWorld world = CreateWorldWithLeague(seriesOverride: null);

            foreach (CompetitionState competition in world.Competitions)
            foreach (CompetitionRoundState round in competition.Schedule)
            foreach (CompetitionSeriesState series in round.Series)
            {
                Assert.That(series.Resolved, Is.False);
                Assert.That(series.Result, Is.Null);
            }
        }

        [Test]
        public void ValidatorRejectsResolvedSeriesWithNullResult()
        {
            CompetitionSeriesState overridden = new CompetitionSeriesState(scheduledDay: 2, "org_001", "org_008", resolved: true, result: null);
            SaveWorld world = CreateWorldWithLeague(seriesOverride: overridden);

            WorldValidationResult result = new WorldValidator().Validate(world);
            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Errors.Any(e => e.Contains("resolved series requires a result")), Is.True);
        }

        [Test]
        public void ValidatorAcceptsValidResolvedSeriesResult()
        {
            TeamLineupState lineupA = new TeamLineupState(
                "org_001",
                new[] { new PlayerHeroAssignmentState("org_001", "player_001", "hero_001") });
            TeamLineupState lineupB = new TeamLineupState(
                "org_008",
                new[] { new PlayerHeroAssignmentState("org_008", "player_002", "hero_002") });
            DraftResultState draft = new DraftResultState(
                "org_001",
                "org_008",
                teamPicks: new[]
                {
                    new PlayerHeroAssignmentState("org_001", "player_001", "hero_001"),
                    new PlayerHeroAssignmentState("org_008", "player_002", "hero_002"),
                },
                pickEvents: new[]
                {
                    new DraftPickEventState("org_001", "player_001", "hero_001"),
                    new DraftPickEventState("org_008", "player_002", "hero_002"),
                },
                draftSeed: 999);

            var seriesResult = new SeriesResultState(
                organizationAId: "org_001",
                organizationBId: "org_008",
                winnerOrganizationId: "org_001",
                loserOrganizationId: "org_008",
                organizationAGameWins: 2,
                organizationBGameWins: 1,
                bestOf: 3,
                gameResults: new[]
                {
                    new GameResultState(1, "org_001", 111, lineupA, lineupB, draft),
                    new GameResultState(2, "org_008", 222, lineupA, lineupB, draft),
                    new GameResultState(3, "org_001", 333, lineupA, lineupB, draft),
                });

            CompetitionSeriesState overridden = new CompetitionSeriesState(scheduledDay: 2, "org_001", "org_008", resolved: true, result: seriesResult);
            SaveWorld world = CreateWorldWithLeague(seriesOverride: overridden);

            WorldValidationResult result = new WorldValidator().Validate(world);
            Assert.That(result.IsValid, Is.True, string.Join("\n", result.Errors));
        }

        [Test]
        public void ValidatorRejectsResultThatDoesNotMatchScheduledOrganizations()
        {
            TeamLineupState lineupA = new TeamLineupState(
                "org_002",
                new[] { new PlayerHeroAssignmentState("org_002", "player_001", "hero_001") });
            TeamLineupState lineupB = new TeamLineupState(
                "org_003",
                new[] { new PlayerHeroAssignmentState("org_003", "player_002", "hero_002") });
            DraftResultState draft = new DraftResultState(
                "org_002",
                "org_003",
                teamPicks: new[]
                {
                    new PlayerHeroAssignmentState("org_002", "player_001", "hero_001"),
                    new PlayerHeroAssignmentState("org_003", "player_002", "hero_002"),
                },
                pickEvents: new[]
                {
                    new DraftPickEventState("org_002", "player_001", "hero_001"),
                    new DraftPickEventState("org_003", "player_002", "hero_002"),
                },
                draftSeed: 999);

            var seriesResult = new SeriesResultState(
                organizationAId: "org_002",
                organizationBId: "org_003",
                winnerOrganizationId: "org_002",
                loserOrganizationId: "org_003",
                organizationAGameWins: 2,
                organizationBGameWins: 0,
                bestOf: 3,
                gameResults: new[]
                {
                    new GameResultState(1, "org_002", 111, lineupA, lineupB, draft),
                    new GameResultState(2, "org_002", 222, lineupA, lineupB, draft),
                });

            CompetitionSeriesState overridden = new CompetitionSeriesState(scheduledDay: 2, "org_001", "org_008", resolved: true, result: seriesResult);
            SaveWorld world = CreateWorldWithLeague(seriesOverride: overridden);

            WorldValidationResult result = new WorldValidator().Validate(world);
            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Errors.Any(e => e.Contains("series result organizations must match schedule")), Is.True);
        }

        [Test]
        public void WorldValidatorRejectsUnresolvedSeriesWithNonNullResult()
        {
            TeamLineupState lineupA = new TeamLineupState(
                "org_001",
                new[] { new PlayerHeroAssignmentState("org_001", "player_001", "hero_001") });
            TeamLineupState lineupB = new TeamLineupState(
                "org_008",
                new[] { new PlayerHeroAssignmentState("org_008", "player_002", "hero_002") });
            DraftResultState draft = new DraftResultState(
                "org_001",
                "org_008",
                teamPicks: new[]
                {
                    new PlayerHeroAssignmentState("org_001", "player_001", "hero_001"),
                    new PlayerHeroAssignmentState("org_008", "player_002", "hero_002"),
                },
                pickEvents: new[]
                {
                    new DraftPickEventState("org_001", "player_001", "hero_001"),
                    new DraftPickEventState("org_008", "player_002", "hero_002"),
                },
                draftSeed: 999);

            var seriesResult = new SeriesResultState(
                organizationAId: "org_001",
                organizationBId: "org_008",
                winnerOrganizationId: "org_001",
                loserOrganizationId: "org_008",
                organizationAGameWins: 2,
                organizationBGameWins: 0,
                bestOf: 3,
                gameResults: new[]
                {
                    new GameResultState(1, "org_001", 111, lineupA, lineupB, draft),
                    new GameResultState(2, "org_001", 222, lineupA, lineupB, draft),
                });

            CompetitionSeriesState overridden = new CompetitionSeriesState(scheduledDay: 2, "org_001", "org_008", resolved: false, result: seriesResult);
            SaveWorld world = CreateWorldWithLeague(seriesOverride: overridden);

            WorldValidationResult result = new WorldValidator().Validate(world);
            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Errors.Any(e => e.Contains("unresolved series must not have a result")), Is.True);
        }

        [Test]
        public void WorldValidatorRejectsResultWinnerThatDoesNotExistInWorld()
        {
            TeamLineupState lineupA = new TeamLineupState(
                "org_001",
                new[] { new PlayerHeroAssignmentState("org_001", "player_001", "hero_001") });
            TeamLineupState lineupB = new TeamLineupState(
                "org_008",
                new[] { new PlayerHeroAssignmentState("org_008", "player_002", "hero_002") });
            DraftResultState draft = new DraftResultState(
                "org_001",
                "org_008",
                teamPicks: new[]
                {
                    new PlayerHeroAssignmentState("org_001", "player_001", "hero_001"),
                    new PlayerHeroAssignmentState("org_008", "player_002", "hero_002"),
                },
                pickEvents: new[]
                {
                    new DraftPickEventState("org_001", "player_001", "hero_001"),
                    new DraftPickEventState("org_008", "player_002", "hero_002"),
                },
                draftSeed: 999);

            var seriesResult = new SeriesResultState(
                organizationAId: "org_001",
                organizationBId: "org_008",
                winnerOrganizationId: "org_999",
                loserOrganizationId: "org_008",
                organizationAGameWins: 2,
                organizationBGameWins: 0,
                bestOf: 3,
                gameResults: new[]
                {
                    new GameResultState(1, "org_001", 111, lineupA, lineupB, draft),
                    new GameResultState(2, "org_001", 222, lineupA, lineupB, draft),
                });

            CompetitionSeriesState overridden = new CompetitionSeriesState(scheduledDay: 2, "org_001", "org_008", resolved: true, result: seriesResult);
            SaveWorld world = CreateWorldWithLeague(seriesOverride: overridden);

            WorldValidationResult result = new WorldValidator().Validate(world);
            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Errors.Any(e => e.Contains("series winner organization 'org_999' does not exist")), Is.True, string.Join("\n", result.Errors));
        }

        [Test]
        public void WorldValidatorRejectsResultLoserThatDoesNotExistInWorld()
        {
            TeamLineupState lineupA = new TeamLineupState(
                "org_001",
                new[] { new PlayerHeroAssignmentState("org_001", "player_001", "hero_001") });
            TeamLineupState lineupB = new TeamLineupState(
                "org_008",
                new[] { new PlayerHeroAssignmentState("org_008", "player_002", "hero_002") });
            DraftResultState draft = new DraftResultState(
                "org_001",
                "org_008",
                teamPicks: new[]
                {
                    new PlayerHeroAssignmentState("org_001", "player_001", "hero_001"),
                    new PlayerHeroAssignmentState("org_008", "player_002", "hero_002"),
                },
                pickEvents: new[]
                {
                    new DraftPickEventState("org_001", "player_001", "hero_001"),
                    new DraftPickEventState("org_008", "player_002", "hero_002"),
                },
                draftSeed: 999);

            var seriesResult = new SeriesResultState(
                organizationAId: "org_001",
                organizationBId: "org_008",
                winnerOrganizationId: "org_001",
                loserOrganizationId: "org_999",
                organizationAGameWins: 2,
                organizationBGameWins: 0,
                bestOf: 3,
                gameResults: new[]
                {
                    new GameResultState(1, "org_001", 111, lineupA, lineupB, draft),
                    new GameResultState(2, "org_001", 222, lineupA, lineupB, draft),
                });

            CompetitionSeriesState overridden = new CompetitionSeriesState(scheduledDay: 2, "org_001", "org_008", resolved: true, result: seriesResult);
            SaveWorld world = CreateWorldWithLeague(seriesOverride: overridden);

            WorldValidationResult result = new WorldValidator().Validate(world);
            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Errors.Any(e => e.Contains("series loser organization 'org_999' does not exist")), Is.True, string.Join("\n", result.Errors));
        }

        private static SaveWorld CreateWorldWithLeague(CompetitionSeriesState seriesOverride)
        {
            var heroes = new[] { new HeroDefinition("hero_001", "Blazewing", 92, 19, 1.1f) };

            var comfort = new PlayerHeroComfortProfile(50, new Dictionary<string, int>());
            var players = new[]
            {
                new PlayerState("player_001", "Lucas", "Rocha", "Volt", "carry", 67, 62, comfort),
            };

            IReadOnlyList<OrganizationState> orgs = Enumerable.Range(1, 8)
                .Select(i => new OrganizationState($"org_{i:000}", $"Org {i:000}", $"O{i:000}"))
                .ToList();

            CompetitionState league = new LeagueGenerator().GeneratePrototypeLeague(orgs);

            if (seriesOverride != null)
            {
                // Replace the first series in the first round (known pairing for org_001/org_008 in round 1).
                var firstRound = league.Schedule[0];
                var updatedSeries = firstRound.Series.ToList();
                updatedSeries[0] = seriesOverride;

                var updatedRound = new CompetitionRoundState(firstRound.RoundNumber, updatedSeries);
                var updatedSchedule = league.Schedule.ToList();
                updatedSchedule[0] = updatedRound;

                league = new CompetitionState(
                    id: league.Id,
                    name: league.Name,
                    seasonId: league.SeasonId,
                    competitionType: league.CompetitionType,
                    formatId: league.FormatId,
                    bestOf: league.BestOf,
                    resolutionType: league.ResolutionType,
                    tiebreakOrder: league.TiebreakOrder,
                    participantOrganizationIds: league.ParticipantOrganizationIds,
                    totalRounds: league.TotalRounds,
                    schedule: updatedSchedule);
            }

            var roster = new RosterState(
                new[]
                {
                    new KeyValuePair<string, IEnumerable<KeyValuePair<string, RosterSlotState>>>("org_001", new[]
                    {
                        new KeyValuePair<string, RosterSlotState>("player_001", new RosterSlotState("Balanced"))
                    })
                },
                System.Array.Empty<string>());

            return new SaveWorld(
                career: new CareerState("Test Career", 2026, 12345),
                heroCatalog: new HeroCatalog(heroes),
                players: players,
                organizations: orgs,
                roster: roster,
                competitions: new[] { league });
        }
    }
}

