using System;
using System.Collections.Generic;
using System.Linq;
using EsportsManager.Domain.Content;
using EsportsManager.Domain.Management;
using EsportsManager.Domain.Match;
using EsportsManager.Domain.Save;
using NUnit.Framework;

namespace EsportsManager.Tests
{
    public sealed class CompetitionProgressionServiceTests
    {
        [Test]
        public void ResolveNextScheduledRoundAiOnly_ResolvesNextEligibleScheduledRoundAtOrAfterCurrentDay()
        {
            var (competition, playersByOrg, heroes, playersById, heroesById, idSets) = CreateFixture();

            // Round 1 is scheduled later; round 2 is scheduled earlier -> should resolve round 2.
            competition = CreateCompetitionWithCustomSchedule(
                bestOf: 3,
                new CompetitionRoundState(1, new[]
                {
                    new CompetitionSeriesState(scheduledDay: 10, "org_a", "org_b", resolved: false, result: null),
                }),
                new CompetitionRoundState(2, new[]
                {
                    new CompetitionSeriesState(scheduledDay: 2, "org_b", "org_c", resolved: false, result: null),
                }));

            CompetitionProgressionResult result = CreateService().ResolveNextScheduledRoundAiOnly(
                competition,
                currentDay: 1,
                baseSeed: 123,
                playersByOrganizationId: playersByOrg,
                availableHeroes: heroes,
                playersById: playersById,
                heroesById: heroesById,
                existingOrganizationIds: idSets.orgIds,
                existingPlayerIds: idSets.playerIds,
                existingHeroIds: idSets.heroIds);

            Assert.That(result.ResolvedRoundNumber, Is.EqualTo(2));

            CompetitionRoundState round2 = result.UpdatedCompetition.Schedule.Single(r => r.RoundNumber == 2);
            Assert.That(round2.Series.All(s => s.Resolved), Is.True);
            Assert.That(round2.Series.All(s => s.Result != null), Is.True);
        }

        [Test]
        public void ResolveNextScheduledRoundAiOnly_SkipsFullyResolvedEarlierRounds()
        {
            var (competition, playersByOrg, heroes, playersById, heroesById, idSets) = CreateFixture();
            var resolvedSeries = new CompetitionSeriesState(
                scheduledDay: 1,
                organizationAId: "org_a",
                organizationBId: "org_b",
                resolved: true,
                result: CreateDummySeriesResult("org_a", "org_b"));

            competition = CreateCompetitionWithCustomSchedule(
                bestOf: 3,
                new CompetitionRoundState(1, new[] { resolvedSeries }),
                new CompetitionRoundState(2, new[]
                {
                    new CompetitionSeriesState(scheduledDay: 2, "org_b", "org_c", resolved: false, result: null),
                }));

            CompetitionProgressionResult result = CreateService().ResolveNextScheduledRoundAiOnly(
                competition,
                currentDay: 1,
                baseSeed: 123,
                playersByOrganizationId: playersByOrg,
                availableHeroes: heroes,
                playersById: playersById,
                heroesById: heroesById,
                existingOrganizationIds: idSets.orgIds,
                existingPlayerIds: idSets.playerIds,
                existingHeroIds: idSets.heroIds);

            Assert.That(result.ResolvedRoundNumber, Is.EqualTo(2));
        }

        [Test]
        public void ResolveNextScheduledRoundAiOnly_ReturnsUnchangedCompetitionWhenNoEligibleUnresolvedRoundExists()
        {
            var (competition, playersByOrg, heroes, playersById, heroesById, idSets) = CreateFixture();

            // Unresolved series is before current day -> not eligible.
            competition = CreateCompetitionWithCustomSchedule(
                bestOf: 3,
                new CompetitionRoundState(1, new[]
                {
                    new CompetitionSeriesState(scheduledDay: 1, "org_a", "org_b", resolved: false, result: null),
                }));

            CompetitionProgressionResult result = CreateService().ResolveNextScheduledRoundAiOnly(
                competition,
                currentDay: 2,
                baseSeed: 123,
                playersByOrganizationId: playersByOrg,
                availableHeroes: heroes,
                playersById: playersById,
                heroesById: heroesById,
                existingOrganizationIds: idSets.orgIds,
                existingPlayerIds: idSets.playerIds,
                existingHeroIds: idSets.heroIds);

            Assert.That(result.UpdatedCompetition, Is.SameAs(competition));
            Assert.That(result.ResolvedRoundNumber, Is.Null);
            Assert.That(result.IsCompetitionFinished, Is.False);
            Assert.That(result.Standings, Is.Not.Null);
            Assert.That(result.Standings.CompetitionId, Is.EqualTo(competition.Id));
        }

        [Test]
        public void ResolveNextScheduledRoundAiOnly_CalculatesStandingsFromUpdatedCompetition()
        {
            var (competition, playersByOrg, heroes, playersById, heroesById, idSets) = CreateFixture();
            competition = CreateCompetitionWithCustomSchedule(
                bestOf: 3,
                new CompetitionRoundState(1, new[]
                {
                    new CompetitionSeriesState(scheduledDay: 1, "org_a", "org_b", resolved: false, result: null),
                }));

            CompetitionProgressionResult result = CreateService().ResolveNextScheduledRoundAiOnly(
                competition,
                currentDay: 1,
                baseSeed: 123,
                playersByOrganizationId: playersByOrg,
                availableHeroes: heroes,
                playersById: playersById,
                heroesById: heroesById,
                existingOrganizationIds: idSets.orgIds,
                existingPlayerIds: idSets.playerIds,
                existingHeroIds: idSets.heroIds);

            Assert.That(result.ResolvedRoundNumber, Is.EqualTo(1));
            Assert.That(result.Standings, Is.Not.Null);
            Assert.That(result.Standings.Entries.Count, Is.EqualTo(result.UpdatedCompetition.ParticipantOrganizationIds.Count));
        }

        [Test]
        public void ResolveNextScheduledRoundAiOnly_ReportsIsCompetitionFinishedCorrectly()
        {
            var (competition, playersByOrg, heroes, playersById, heroesById, idSets) = CreateFixture();

            // One unresolved series; resolving it should finish competition.
            competition = CreateCompetitionWithCustomSchedule(
                bestOf: 3,
                new CompetitionRoundState(1, new[]
                {
                    new CompetitionSeriesState(scheduledDay: 1, "org_a", "org_b", resolved: false, result: null),
                }));

            CompetitionProgressionResult result = CreateService().ResolveNextScheduledRoundAiOnly(
                competition,
                currentDay: 1,
                baseSeed: 123,
                playersByOrganizationId: playersByOrg,
                availableHeroes: heroes,
                playersById: playersById,
                heroesById: heroesById,
                existingOrganizationIds: idSets.orgIds,
                existingPlayerIds: idSets.playerIds,
                existingHeroIds: idSets.heroIds);

            Assert.That(result.IsCompetitionFinished, Is.True);
        }

        [Test]
        public void ResolveNextScheduledRoundAiOnly_DoesNotMutateOriginalCompetition()
        {
            var (competition, playersByOrg, heroes, playersById, heroesById, idSets) = CreateFixture();
            competition = CreateCompetitionWithCustomSchedule(
                bestOf: 3,
                new CompetitionRoundState(1, new[]
                {
                    new CompetitionSeriesState(scheduledDay: 1, "org_a", "org_b", resolved: false, result: null),
                }));

            CompetitionRoundState originalRound = competition.Schedule[0];
            CompetitionSeriesState originalSeries = competition.Schedule[0].Series[0];

            _ = CreateService().ResolveNextScheduledRoundAiOnly(
                competition,
                currentDay: 1,
                baseSeed: 123,
                playersByOrganizationId: playersByOrg,
                availableHeroes: heroes,
                playersById: playersById,
                heroesById: heroesById,
                existingOrganizationIds: idSets.orgIds,
                existingPlayerIds: idSets.playerIds,
                existingHeroIds: idSets.heroIds);

            Assert.That(competition.Schedule[0], Is.SameAs(originalRound));
            Assert.That(competition.Schedule[0].Series[0], Is.SameAs(originalSeries));
            Assert.That(originalSeries.Resolved, Is.False);
            Assert.That(originalSeries.Result, Is.Null);
        }

        [Test]
        public void ResolveNextScheduledRoundAiOnly_IsDeterministicWithSameInputsBaseSeed()
        {
            var (competition, playersByOrg, heroes, playersById, heroesById, idSets) = CreateFixture();
            competition = CreateCompetitionWithCustomSchedule(
                bestOf: 3,
                new CompetitionRoundState(1, new[]
                {
                    new CompetitionSeriesState(scheduledDay: 1, "org_a", "org_b", resolved: false, result: null),
                }));

            var service = CreateService();

            CompetitionProgressionResult a = service.ResolveNextScheduledRoundAiOnly(
                competition,
                currentDay: 1,
                baseSeed: 777,
                playersByOrganizationId: playersByOrg,
                availableHeroes: heroes,
                playersById: playersById,
                heroesById: heroesById,
                existingOrganizationIds: idSets.orgIds,
                existingPlayerIds: idSets.playerIds,
                existingHeroIds: idSets.heroIds);

            CompetitionProgressionResult b = service.ResolveNextScheduledRoundAiOnly(
                competition,
                currentDay: 1,
                baseSeed: 777,
                playersByOrganizationId: playersByOrg,
                availableHeroes: heroes,
                playersById: playersById,
                heroesById: heroesById,
                existingOrganizationIds: idSets.orgIds,
                existingPlayerIds: idSets.playerIds,
                existingHeroIds: idSets.heroIds);

            Assert.That(b.ResolvedRoundNumber, Is.EqualTo(a.ResolvedRoundNumber));

            SeriesResultState rA = a.UpdatedCompetition.Schedule[0].Series[0].Result;
            SeriesResultState rB = b.UpdatedCompetition.Schedule[0].Series[0].Result;
            Assert.That(rB.WinnerOrganizationId, Is.EqualTo(rA.WinnerOrganizationId));
            Assert.That(rB.OrganizationAGameWins, Is.EqualTo(rA.OrganizationAGameWins));
            Assert.That(rB.OrganizationBGameWins, Is.EqualTo(rA.OrganizationBGameWins));
            Assert.That(rB.GameResults.Count, Is.EqualTo(rA.GameResults.Count));
        }

        private static CompetitionProgressionService CreateService()
        {
            var seriesSimulator = new SeriesSimulator(
                draftAutoResolver: new DraftAutoResolver(new AiDraftPickService()),
                simulationInputBuilder: new GameSimulationInputBuilder(),
                matchSimulator: new MatchSimulator());

            var roundResolver = new CompetitionRoundResolver(seriesSimulator, new CompetitionResultApplier());

            return new CompetitionProgressionService(
                queryService: new CompetitionQueryService(),
                roundResolver: roundResolver,
                standingsCalculator: new StandingsCalculator());
        }

        private static (CompetitionState competition,
            Dictionary<string, IReadOnlyList<PlayerState>> playersByOrg,
            List<HeroDefinition> heroes,
            Dictionary<string, PlayerState> playersById,
            Dictionary<string, HeroDefinition> heroesById,
            (HashSet<string> orgIds, HashSet<string> playerIds, HashSet<string> heroIds) idSets) CreateFixture()
        {
            var heroes = Enumerable.Range(1, 6)
                .Select(i => new HeroDefinition($"hero_{i}", $"Hero {i}", 100, 10, 2f))
                .ToList();

            var comfort = new PlayerHeroComfortProfile(50, new Dictionary<string, int>());
            IReadOnlyList<PlayerState> orgAPlayers = new[]
            {
                new PlayerState("a1","A","1","a1","carry",50,50,comfort),
                new PlayerState("a2","A","2","a2","carry",50,50,comfort),
                new PlayerState("a3","A","3","a3","carry",50,50,comfort),
            };
            IReadOnlyList<PlayerState> orgBPlayers = new[]
            {
                new PlayerState("b1","B","1","b1","carry",50,50,comfort),
                new PlayerState("b2","B","2","b2","carry",50,50,comfort),
                new PlayerState("b3","B","3","b3","carry",50,50,comfort),
            };
            IReadOnlyList<PlayerState> orgCPlayers = new[]
            {
                new PlayerState("c1","C","1","c1","carry",50,50,comfort),
                new PlayerState("c2","C","2","c2","carry",50,50,comfort),
                new PlayerState("c3","C","3","c3","carry",50,50,comfort),
            };

            var playersByOrg = new Dictionary<string, IReadOnlyList<PlayerState>>
            {
                ["org_a"] = orgAPlayers,
                ["org_b"] = orgBPlayers,
                ["org_c"] = orgCPlayers,
            };

            var allPlayers = orgAPlayers.Concat(orgBPlayers).Concat(orgCPlayers).ToDictionary(p => p.Id);
            var heroesById = heroes.ToDictionary(h => h.Id);

            var competition = new CompetitionState(
                id: "comp_001",
                name: "Test",
                seasonId: "season_001",
                competitionType: "league",
                formatId: "rr",
                bestOf: 3,
                resolutionType: "series",
                tiebreakOrder: new[] { "series_wins" },
                participantOrganizationIds: new[] { "org_a", "org_b", "org_c" },
                totalRounds: 0,
                schedule: Array.Empty<CompetitionRoundState>());

            return (
                competition,
                playersByOrg,
                heroes,
                allPlayers,
                heroesById,
                (new HashSet<string> { "org_a", "org_b", "org_c" }, new HashSet<string>(allPlayers.Keys), new HashSet<string>(heroesById.Keys)));
        }

        private static CompetitionState CreateCompetitionWithCustomSchedule(int bestOf, params CompetitionRoundState[] rounds)
        {
            var participants = new List<string>(new[] { "org_a", "org_b", "org_c" });

            return new CompetitionState(
                id: "comp_001",
                name: "Test",
                seasonId: "season_001",
                competitionType: "league",
                formatId: "rr",
                bestOf: bestOf,
                resolutionType: "series",
                tiebreakOrder: new[] { "series_wins" },
                participantOrganizationIds: participants,
                totalRounds: rounds.Length,
                schedule: rounds);
        }

        private static SeriesResultState CreateDummySeriesResult(string orgA, string orgB)
        {
            return new SeriesResultState(orgA, orgB, orgA, orgB, 2, 0, 3, new List<GameResultState>());
        }
    }
}

