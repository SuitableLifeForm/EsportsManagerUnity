using System.Collections.Generic;
using System.Linq;
using EsportsManager.Domain.Results;
using EsportsManager.Domain.Save;
using NUnit.Framework;

namespace EsportsManager.Tests
{
    public sealed class SeriesResultValidatorTests
    {
        private static readonly HashSet<string> HeroIds = new HashSet<string> { "hero_001", "hero_002", "hero_003" };

        private static TeamLineupState CreateLineup(string organizationId, params (string playerId, string heroId)[] assignments)
        {
            return new TeamLineupState(
                organizationId,
                assignments.Select(a => new PlayerHeroAssignmentState(organizationId, a.playerId, a.heroId)));
        }

        private static DraftResultState CreateDraftResult(
            string organizationAId,
            string organizationBId,
            int draftSeed,
            IEnumerable<PlayerHeroAssignmentState> teamPicks = null,
            IEnumerable<DraftPickEventState> pickEvents = null)
        {
            var picks = teamPicks?.ToList() ?? new List<PlayerHeroAssignmentState>
            {
                new PlayerHeroAssignmentState(organizationAId, "player_001", "hero_001"),
                new PlayerHeroAssignmentState(organizationBId, "player_008", "hero_002"),
            };

            var events = pickEvents?.ToList() ?? new List<DraftPickEventState>
            {
                new DraftPickEventState(organizationAId, "player_001", "hero_001"),
                new DraftPickEventState(organizationBId, "player_008", "hero_002"),
            };

            return new DraftResultState(organizationAId, organizationBId, picks, events, draftSeed);
        }

        private static GameResultState CreateGame(
            int gameIndex,
            string winnerOrganizationId,
            int simulationSeed,
            TeamLineupState teamALineup,
            TeamLineupState teamBLineup,
            DraftResultState draftResult)
        {
            return new GameResultState(gameIndex, winnerOrganizationId, simulationSeed, teamALineup, teamBLineup, draftResult);
        }

        [Test]
        public void Validate_AcceptsValidBestOf3Result()
        {
            var orgIds = new HashSet<string> { "org_001", "org_008" };
            var playerIds = new HashSet<string> { "player_001", "player_008" };

            TeamLineupState lineupA = CreateLineup("org_001", ("player_001", "hero_001"));
            TeamLineupState lineupB = CreateLineup("org_008", ("player_008", "hero_002"));
            DraftResultState draft = CreateDraftResult("org_001", "org_008", draftSeed: 999);

            var result = new SeriesResultState(
                organizationAId: "org_001",
                organizationBId: "org_008",
                winnerOrganizationId: "org_001",
                loserOrganizationId: "org_008",
                organizationAGameWins: 2,
                organizationBGameWins: 1,
                bestOf: 3,
                gameResults: new[]
                {
                    CreateGame(1, "org_001", 111, lineupA, lineupB, draft),
                    CreateGame(2, "org_008", 222, lineupA, lineupB, draft),
                    CreateGame(3, "org_001", 333, lineupA, lineupB, draft),
                });

            IReadOnlyList<string> errors = SeriesResultValidator.Validate(
                result,
                scheduledOrganizationAId: "org_001",
                scheduledOrganizationBId: "org_008",
                competitionBestOf: 3,
                existingOrganizationIds: orgIds,
                existingPlayerIds: playerIds,
                existingHeroIds: HeroIds);

            Assert.That(errors, Is.Empty, string.Join("\n", errors));
        }

        [Test]
        public void Validate_RejectsWinnerThatDoesNotMatchGameWins()
        {
            var orgIds = new HashSet<string> { "org_001", "org_008" };
            var playerIds = new HashSet<string> { "player_001", "player_008" };
            TeamLineupState lineupA = CreateLineup("org_001", ("player_001", "hero_001"));
            TeamLineupState lineupB = CreateLineup("org_008", ("player_008", "hero_002"));
            DraftResultState draft = CreateDraftResult("org_001", "org_008", draftSeed: 999);

            var result = new SeriesResultState(
                organizationAId: "org_001",
                organizationBId: "org_008",
                winnerOrganizationId: "org_008",
                loserOrganizationId: "org_001",
                organizationAGameWins: 2,
                organizationBGameWins: 0,
                bestOf: 3,
                gameResults: new[]
                {
                    CreateGame(1, "org_001", 111, lineupA, lineupB, draft),
                    CreateGame(2, "org_001", 222, lineupA, lineupB, draft),
                });

            IReadOnlyList<string> errors = SeriesResultValidator.Validate(
                result,
                scheduledOrganizationAId: "org_001",
                scheduledOrganizationBId: "org_008",
                competitionBestOf: 3,
                existingOrganizationIds: orgIds,
                existingPlayerIds: playerIds,
                existingHeroIds: HeroIds);

            Assert.That(errors.Any(e => e.Contains("winner must match game wins")), Is.True, string.Join("\n", errors));
        }

        [Test]
        public void Validate_RejectsGameResultsCountMismatch()
        {
            var orgIds = new HashSet<string> { "org_001", "org_008" };
            var playerIds = new HashSet<string> { "player_001", "player_008" };
            TeamLineupState lineupA = CreateLineup("org_001", ("player_001", "hero_001"));
            TeamLineupState lineupB = CreateLineup("org_008", ("player_008", "hero_002"));
            DraftResultState draft = CreateDraftResult("org_001", "org_008", draftSeed: 999);

            var result = new SeriesResultState(
                organizationAId: "org_001",
                organizationBId: "org_008",
                winnerOrganizationId: "org_001",
                loserOrganizationId: "org_008",
                organizationAGameWins: 2,
                organizationBGameWins: 0,
                bestOf: 3,
                gameResults: new[]
                {
                    CreateGame(1, "org_001", 111, lineupA, lineupB, draft),
                });

            IReadOnlyList<string> errors = SeriesResultValidator.Validate(
                result,
                scheduledOrganizationAId: "org_001",
                scheduledOrganizationBId: "org_008",
                competitionBestOf: 3,
                existingOrganizationIds: orgIds,
                existingPlayerIds: playerIds,
                existingHeroIds: HeroIds);

            Assert.That(errors.Any(e => e.Contains("game result count must equal total game wins")), Is.True, string.Join("\n", errors));
        }

        [Test]
        public void Validate_RejectsDuplicateGameIndexes()
        {
            var orgIds = new HashSet<string> { "org_001", "org_008" };
            var playerIds = new HashSet<string> { "player_001", "player_008" };
            TeamLineupState lineupA = CreateLineup("org_001", ("player_001", "hero_001"));
            TeamLineupState lineupB = CreateLineup("org_008", ("player_008", "hero_002"));
            DraftResultState draft = CreateDraftResult("org_001", "org_008", draftSeed: 999);

            var result = new SeriesResultState(
                organizationAId: "org_001",
                organizationBId: "org_008",
                winnerOrganizationId: "org_001",
                loserOrganizationId: "org_008",
                organizationAGameWins: 2,
                organizationBGameWins: 0,
                bestOf: 3,
                gameResults: new[]
                {
                    CreateGame(1, "org_001", 111, lineupA, lineupB, draft),
                    CreateGame(1, "org_001", 222, lineupA, lineupB, draft),
                });

            IReadOnlyList<string> errors = SeriesResultValidator.Validate(
                result,
                scheduledOrganizationAId: "org_001",
                scheduledOrganizationBId: "org_008",
                competitionBestOf: 3,
                existingOrganizationIds: orgIds,
                existingPlayerIds: playerIds,
                existingHeroIds: HeroIds);

            Assert.That(errors.Any(e => e.Contains("is duplicated")), Is.True, string.Join("\n", errors));
        }

        [Test]
        public void Validate_RejectsWinnerNotOneOfScheduledOrganizations()
        {
            var orgIds = new HashSet<string> { "org_001", "org_008", "org_999" };
            var playerIds = new HashSet<string> { "player_001", "player_008" };
            TeamLineupState lineupA = CreateLineup("org_001", ("player_001", "hero_001"));
            TeamLineupState lineupB = CreateLineup("org_008", ("player_008", "hero_002"));
            DraftResultState draft = CreateDraftResult("org_001", "org_008", draftSeed: 999);

            var result = new SeriesResultState(
                organizationAId: "org_001",
                organizationBId: "org_008",
                winnerOrganizationId: "org_999",
                loserOrganizationId: "org_008",
                organizationAGameWins: 2,
                organizationBGameWins: 0,
                bestOf: 3,
                gameResults: new[]
                {
                    CreateGame(1, "org_001", 111, lineupA, lineupB, draft),
                    CreateGame(2, "org_001", 222, lineupA, lineupB, draft),
                });

            IReadOnlyList<string> errors = SeriesResultValidator.Validate(
                result,
                scheduledOrganizationAId: "org_001",
                scheduledOrganizationBId: "org_008",
                competitionBestOf: 3,
                existingOrganizationIds: orgIds,
                existingPlayerIds: playerIds,
                existingHeroIds: HeroIds);

            Assert.That(errors.Any(e => e.Contains("Series winner must be one of the scheduled organizations.")), Is.True, string.Join("\n", errors));
        }

        [Test]
        public void Validate_RejectsLoserNotOneOfScheduledOrganizations()
        {
            var orgIds = new HashSet<string> { "org_001", "org_008", "org_999" };
            var playerIds = new HashSet<string> { "player_001", "player_008" };
            TeamLineupState lineupA = CreateLineup("org_001", ("player_001", "hero_001"));
            TeamLineupState lineupB = CreateLineup("org_008", ("player_008", "hero_002"));
            DraftResultState draft = CreateDraftResult("org_001", "org_008", draftSeed: 999);

            var result = new SeriesResultState(
                organizationAId: "org_001",
                organizationBId: "org_008",
                winnerOrganizationId: "org_001",
                loserOrganizationId: "org_999",
                organizationAGameWins: 2,
                organizationBGameWins: 0,
                bestOf: 3,
                gameResults: new[]
                {
                    CreateGame(1, "org_001", 111, lineupA, lineupB, draft),
                    CreateGame(2, "org_001", 222, lineupA, lineupB, draft),
                });

            IReadOnlyList<string> errors = SeriesResultValidator.Validate(
                result,
                scheduledOrganizationAId: "org_001",
                scheduledOrganizationBId: "org_008",
                competitionBestOf: 3,
                existingOrganizationIds: orgIds,
                existingPlayerIds: playerIds,
                existingHeroIds: HeroIds);

            Assert.That(errors.Any(e => e.Contains("Series loser must be one of the scheduled organizations.")), Is.True, string.Join("\n", errors));
        }

        [Test]
        public void Validate_RejectsWinnerEqualsLoser()
        {
            var orgIds = new HashSet<string> { "org_001", "org_008" };
            var playerIds = new HashSet<string> { "player_001", "player_008" };
            TeamLineupState lineupA = CreateLineup("org_001", ("player_001", "hero_001"));
            TeamLineupState lineupB = CreateLineup("org_008", ("player_008", "hero_002"));
            DraftResultState draft = CreateDraftResult("org_001", "org_008", draftSeed: 999);

            var result = new SeriesResultState(
                organizationAId: "org_001",
                organizationBId: "org_008",
                winnerOrganizationId: "org_001",
                loserOrganizationId: "org_001",
                organizationAGameWins: 2,
                organizationBGameWins: 0,
                bestOf: 3,
                gameResults: new[]
                {
                    CreateGame(1, "org_001", 111, lineupA, lineupB, draft),
                    CreateGame(2, "org_001", 222, lineupA, lineupB, draft),
                });

            IReadOnlyList<string> errors = SeriesResultValidator.Validate(
                result,
                scheduledOrganizationAId: "org_001",
                scheduledOrganizationBId: "org_008",
                competitionBestOf: 3,
                existingOrganizationIds: orgIds,
                existingPlayerIds: playerIds,
                existingHeroIds: HeroIds);

            Assert.That(errors.Any(e => e.Contains("winner and loser must be different")), Is.True, string.Join("\n", errors));
        }

        [Test]
        public void Validate_RejectsGameWinnerNotOneOfScheduledOrganizations()
        {
            var orgIds = new HashSet<string> { "org_001", "org_008", "org_999" };
            var playerIds = new HashSet<string> { "player_001", "player_008" };
            TeamLineupState lineupA = CreateLineup("org_001", ("player_001", "hero_001"));
            TeamLineupState lineupB = CreateLineup("org_008", ("player_008", "hero_002"));
            DraftResultState draft = CreateDraftResult("org_001", "org_008", draftSeed: 999);

            var result = new SeriesResultState(
                organizationAId: "org_001",
                organizationBId: "org_008",
                winnerOrganizationId: "org_001",
                loserOrganizationId: "org_008",
                organizationAGameWins: 2,
                organizationBGameWins: 0,
                bestOf: 3,
                gameResults: new[]
                {
                    CreateGame(1, "org_999", 111, lineupA, lineupB, draft),
                    CreateGame(2, "org_001", 222, lineupA, lineupB, draft),
                });

            IReadOnlyList<string> errors = SeriesResultValidator.Validate(
                result,
                scheduledOrganizationAId: "org_001",
                scheduledOrganizationBId: "org_008",
                competitionBestOf: 3,
                existingOrganizationIds: orgIds,
                existingPlayerIds: playerIds,
                existingHeroIds: HeroIds);

            Assert.That(errors.Any(e => e.Contains("Series game winner must be one of the scheduled organizations.")), Is.True, string.Join("\n", errors));
        }

        [Test]
        public void Validate_RejectsMissingLineupAndDraftResult()
        {
            var orgIds = new HashSet<string> { "org_001", "org_008" };
            var playerIds = new HashSet<string> { "player_001", "player_008" };

            var result = new SeriesResultState(
                organizationAId: "org_001",
                organizationBId: "org_008",
                winnerOrganizationId: "org_001",
                loserOrganizationId: "org_008",
                organizationAGameWins: 1,
                organizationBGameWins: 0,
                bestOf: 3,
                gameResults: new[]
                {
                    new GameResultState(1, "org_001", 111, teamALineup: null, teamBLineup: null, draftResult: null),
                });

            IReadOnlyList<string> errors = SeriesResultValidator.Validate(
                result,
                scheduledOrganizationAId: "org_001",
                scheduledOrganizationBId: "org_008",
                competitionBestOf: 3,
                existingOrganizationIds: orgIds,
                existingPlayerIds: playerIds,
                existingHeroIds: HeroIds);

            Assert.That(errors.Any(e => e.Contains("team A lineup is required")), Is.True, string.Join("\n", errors));
            Assert.That(errors.Any(e => e.Contains("team B lineup is required")), Is.True, string.Join("\n", errors));
            Assert.That(errors.Any(e => e.Contains("draft result is required")), Is.True, string.Join("\n", errors));
        }

        [Test]
        public void Validate_RejectsMismatchedLineupAndDraftTeamIds()
        {
            var orgIds = new HashSet<string> { "org_001", "org_008" };
            var playerIds = new HashSet<string> { "player_001", "player_008" };

            TeamLineupState wrongA = CreateLineup("org_008", ("player_001", "hero_001"));
            TeamLineupState wrongB = CreateLineup("org_001", ("player_008", "hero_002"));
            DraftResultState wrongDraft = CreateDraftResult("org_008", "org_001", draftSeed: 999);

            var result = new SeriesResultState(
                organizationAId: "org_001",
                organizationBId: "org_008",
                winnerOrganizationId: "org_001",
                loserOrganizationId: "org_008",
                organizationAGameWins: 1,
                organizationBGameWins: 0,
                bestOf: 3,
                gameResults: new[]
                {
                    CreateGame(1, "org_001", 111, wrongA, wrongB, wrongDraft),
                });

            IReadOnlyList<string> errors = SeriesResultValidator.Validate(
                result,
                scheduledOrganizationAId: "org_001",
                scheduledOrganizationBId: "org_008",
                competitionBestOf: 3,
                existingOrganizationIds: orgIds,
                existingPlayerIds: playerIds,
                existingHeroIds: HeroIds);

            Assert.That(errors.Any(e => e.Contains("team A lineup organization ID must match scheduled organization")), Is.True, string.Join("\n", errors));
            Assert.That(errors.Any(e => e.Contains("team B lineup organization ID must match scheduled organization")), Is.True, string.Join("\n", errors));
            Assert.That(errors.Any(e => e.Contains("draft result organizations must match schedule")), Is.True, string.Join("\n", errors));
        }

        [Test]
        public void Validate_RejectsDraftPickWithUnknownPlayerAndHero()
        {
            var orgIds = new HashSet<string> { "org_001", "org_008" };
            var playerIds = new HashSet<string> { "player_001", "player_008" };

            TeamLineupState lineupA = CreateLineup("org_001", ("player_001", "hero_001"));
            TeamLineupState lineupB = CreateLineup("org_008", ("player_008", "hero_002"));
            DraftResultState draft = CreateDraftResult(
                "org_001",
                "org_008",
                draftSeed: 999,
                teamPicks: new[]
                {
                    new PlayerHeroAssignmentState("org_001", "player_missing", "hero_missing"),
                },
                pickEvents: new[]
                {
                    new DraftPickEventState("org_001", "player_001", "hero_001"),
                });

            var result = new SeriesResultState(
                organizationAId: "org_001",
                organizationBId: "org_008",
                winnerOrganizationId: "org_001",
                loserOrganizationId: "org_008",
                organizationAGameWins: 1,
                organizationBGameWins: 0,
                bestOf: 3,
                gameResults: new[]
                {
                    CreateGame(1, "org_001", 111, lineupA, lineupB, draft),
                });

            IReadOnlyList<string> errors = SeriesResultValidator.Validate(
                result,
                scheduledOrganizationAId: "org_001",
                scheduledOrganizationBId: "org_008",
                competitionBestOf: 3,
                existingOrganizationIds: orgIds,
                existingPlayerIds: playerIds,
                existingHeroIds: HeroIds);

            Assert.That(errors.Any(e => e.Contains("draft pick player 'player_missing' does not exist")), Is.True, string.Join("\n", errors));
            Assert.That(errors.Any(e => e.Contains("draft pick hero 'hero_missing' does not exist")), Is.True, string.Join("\n", errors));
        }
    }
}

