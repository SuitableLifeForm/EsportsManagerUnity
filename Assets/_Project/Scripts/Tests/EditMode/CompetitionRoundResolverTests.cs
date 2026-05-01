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
    public sealed class CompetitionRoundResolverTests
    {
        [Test]
        public void ResolveRoundAiOnly_ResolvesAllUnresolvedSeriesInSelectedRound()
        {
            var (competition, playersByOrg, heroes, playersById, heroesById, idSets) = CreateFixture();

            CompetitionState updated = CreateResolver().ResolveRoundAiOnly(
                competition,
                roundNumber: 1,
                baseSeed: 123,
                playersByOrganizationId: playersByOrg,
                availableHeroes: heroes,
                playersById: playersById,
                heroesById: heroesById,
                existingOrganizationIds: idSets.orgIds,
                existingPlayerIds: idSets.playerIds,
                existingHeroIds: idSets.heroIds);

            CompetitionRoundState round1 = updated.Schedule.Single(r => r.RoundNumber == 1);
            Assert.That(round1.Series.All(s => s.Resolved), Is.True);
            Assert.That(round1.Series.All(s => s.Result != null), Is.True);
        }

        [Test]
        public void ResolveRoundAiOnly_PreservesAlreadyResolvedSeriesAndOtherRounds()
        {
            var (competition, playersByOrg, heroes, playersById, heroesById, idSets) = CreateFixture();

            // Pre-resolve one series in round 1 and create a second round.
            var existingResult = CreateDummySeriesResult("org_a", "org_b");
            var preResolved = new CompetitionSeriesState(scheduledDay: 2, "org_a", "org_b", resolved: true, result: existingResult);
            var round1 = competition.Schedule[0];
            var updatedRound1 = new CompetitionRoundState(round1.RoundNumber, new[] { preResolved, round1.Series[1] });
            var round2 = new CompetitionRoundState(2, new[] { new CompetitionSeriesState(scheduledDay: 4, "org_a", "org_c", false, null) });
            competition = new CompetitionState(
                competition.Id, competition.Name, competition.SeasonId, competition.CompetitionType, competition.FormatId,
                competition.BestOf, competition.ResolutionType, competition.TiebreakOrder, competition.ParticipantOrganizationIds,
                totalRounds: 2, schedule: new[] { updatedRound1, round2 });

            CompetitionState result = CreateResolver().ResolveRoundAiOnly(
                competition,
                roundNumber: 1,
                baseSeed: 123,
                playersByOrganizationId: playersByOrg,
                availableHeroes: heroes,
                playersById: playersById,
                heroesById: heroesById,
                existingOrganizationIds: idSets.orgIds,
                existingPlayerIds: idSets.playerIds,
                existingHeroIds: idSets.heroIds);

            CompetitionSeriesState series0 = result.Schedule[0].Series[0];
            Assert.That(series0.Resolved, Is.True);
            Assert.That(series0.Result, Is.SameAs(existingResult));

            // Round 2 unchanged by reference.
            Assert.That(result.Schedule[1], Is.SameAs(round2));
        }

        [Test]
        public void ResolveRoundAiOnly_IsDeterministic()
        {
            var (competition, playersByOrg, heroes, playersById, heroesById, idSets) = CreateFixture();
            var resolver = CreateResolver();

            CompetitionState a = resolver.ResolveRoundAiOnly(
                competition,
                roundNumber: 1,
                baseSeed: 777,
                playersByOrganizationId: playersByOrg,
                availableHeroes: heroes,
                playersById: playersById,
                heroesById: heroesById,
                existingOrganizationIds: idSets.orgIds,
                existingPlayerIds: idSets.playerIds,
                existingHeroIds: idSets.heroIds);

            CompetitionState b = resolver.ResolveRoundAiOnly(
                competition,
                roundNumber: 1,
                baseSeed: 777,
                playersByOrganizationId: playersByOrg,
                availableHeroes: heroes,
                playersById: playersById,
                heroesById: heroesById,
                existingOrganizationIds: idSets.orgIds,
                existingPlayerIds: idSets.playerIds,
                existingHeroIds: idSets.heroIds);

            SeriesResultState rA = a.Schedule[0].Series[0].Result;
            SeriesResultState rB = b.Schedule[0].Series[0].Result;

            Assert.That(rB.WinnerOrganizationId, Is.EqualTo(rA.WinnerOrganizationId));
            Assert.That(rB.OrganizationAGameWins, Is.EqualTo(rA.OrganizationAGameWins));
            Assert.That(rB.OrganizationBGameWins, Is.EqualTo(rA.OrganizationBGameWins));

            Assert.That(rB.GameResults.Count, Is.EqualTo(rA.GameResults.Count));
            for (int i = 0; i < rA.GameResults.Count; i++)
            {
                Assert.That(rB.GameResults[i].WinnerOrganizationId, Is.EqualTo(rA.GameResults[i].WinnerOrganizationId));
                Assert.That(rB.GameResults[i].SimulationSeed, Is.EqualTo(rA.GameResults[i].SimulationSeed));
                Assert.That(rB.GameResults[i].DraftResult.DraftSeed, Is.EqualTo(rA.GameResults[i].DraftResult.DraftSeed));
            }
        }

        [Test]
        public void ResolveRoundAiOnly_RejectsMissingRound()
        {
            var (competition, playersByOrg, heroes, playersById, heroesById, idSets) = CreateFixture();

            Assert.That(
                () => CreateResolver().ResolveRoundAiOnly(
                    competition,
                    roundNumber: 99,
                    baseSeed: 1,
                    playersByOrganizationId: playersByOrg,
                    availableHeroes: heroes,
                    playersById: playersById,
                    heroesById: heroesById,
                    existingOrganizationIds: idSets.orgIds,
                    existingPlayerIds: idSets.playerIds,
                    existingHeroIds: idSets.heroIds),
                Throws.TypeOf<ArgumentException>());
        }

        [Test]
        public void ResolveRoundAiOnly_RejectsMissingOrganizationPlayers()
        {
            var (competition, playersByOrg, heroes, playersById, heroesById, idSets) = CreateFixture();
            playersByOrg.Remove("org_a");

            Assert.That(
                () => CreateResolver().ResolveRoundAiOnly(
                    competition,
                    roundNumber: 1,
                    baseSeed: 1,
                    playersByOrganizationId: playersByOrg,
                    availableHeroes: heroes,
                    playersById: playersById,
                    heroesById: heroesById,
                    existingOrganizationIds: idSets.orgIds,
                    existingPlayerIds: idSets.playerIds,
                    existingHeroIds: idSets.heroIds),
                Throws.TypeOf<ArgumentException>());
        }

        [Test]
        public void ResolveRoundAiOnly_DoesNotMutateOriginalCompetition()
        {
            var (competition, playersByOrg, heroes, playersById, heroesById, idSets) = CreateFixture();

            _ = CreateResolver().ResolveRoundAiOnly(
                competition,
                roundNumber: 1,
                baseSeed: 123,
                playersByOrganizationId: playersByOrg,
                availableHeroes: heroes,
                playersById: playersById,
                heroesById: heroesById,
                existingOrganizationIds: idSets.orgIds,
                existingPlayerIds: idSets.playerIds,
                existingHeroIds: idSets.heroIds);

            CompetitionRoundState round1 = competition.Schedule[0];
            Assert.That(round1.Series.Any(s => s.Resolved), Is.False);
            Assert.That(round1.Series.Any(s => s.Result != null), Is.False);
        }

        private static CompetitionRoundResolver CreateResolver()
        {
            var seriesSimulator = new SeriesSimulator(
                draftAutoResolver: new DraftAutoResolver(new AiDraftPickService()),
                simulationInputBuilder: new GameSimulationInputBuilder(),
                matchSimulator: new MatchSimulator());

            return new CompetitionRoundResolver(seriesSimulator, new CompetitionResultApplier());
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

            var round1 = new CompetitionRoundState(1, new[]
            {
                new CompetitionSeriesState(scheduledDay: 2, "org_a","org_b", resolved:false, result:null),
                new CompetitionSeriesState(scheduledDay: 2, "org_b","org_c", resolved:false, result:null),
            });
            var round2 = new CompetitionRoundState(2, new[]
            {
                new CompetitionSeriesState(scheduledDay: 4, "org_a","org_c", resolved:false, result:null),
            });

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
                totalRounds: 2,
                schedule: new[] { round1, round2 });

            return (
                competition,
                playersByOrg,
                heroes,
                allPlayers,
                heroesById,
                (new HashSet<string> { "org_a", "org_b", "org_c" }, new HashSet<string>(allPlayers.Keys), new HashSet<string>(heroesById.Keys)));
        }

        private static SeriesResultState CreateDummySeriesResult(string orgA, string orgB)
        {
            return new SeriesResultState(orgA, orgB, orgA, orgB, 2, 0, 3, new List<GameResultState>());
        }
    }
}

