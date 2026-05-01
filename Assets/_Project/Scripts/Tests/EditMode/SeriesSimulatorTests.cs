using System.Collections.Generic;
using System.Linq;
using EsportsManager.Domain.Content;
using EsportsManager.Domain.Match;
using EsportsManager.Domain.Results;
using EsportsManager.Domain.Save;
using NUnit.Framework;

namespace EsportsManager.Tests
{
    public sealed class SeriesSimulatorTests
    {
        [Test]
        public void SimulateAiOnlySeries_BestOf3_ReturnsValidSeriesResult()
        {
            SeriesSimulationRequest request = CreateRequest(baseSeed: 12345);
            SeriesResultState result = CreateSimulator().SimulateAiOnlySeries(request);

            Assert.That(result.BestOf, Is.EqualTo(3));
            Assert.That(result.GameResults.Count, Is.EqualTo(result.OrganizationAGameWins + result.OrganizationBGameWins));
            Assert.That(result.GameResults.Select(g => g.GameIndex).ToList(), Is.EqualTo(Enumerable.Range(1, result.GameResults.Count).ToList()));

            var errors = SeriesResultValidator.Validate(
                result,
                scheduledOrganizationAId: request.OrganizationAId,
                scheduledOrganizationBId: request.OrganizationBId,
                competitionBestOf: request.BestOf,
                existingOrganizationIds: new HashSet<string>(request.ExistingOrganizationIds),
                existingPlayerIds: new HashSet<string>(request.ExistingPlayerIds),
                existingHeroIds: new HashSet<string>(request.ExistingHeroIds));

            Assert.That(errors, Is.Empty, string.Join("\n", errors));
        }

        [Test]
        public void SimulateAiOnlySeries_IsDeterministicForSameRequest()
        {
            SeriesSimulationRequest request = CreateRequest(baseSeed: 999);
            var simulator = CreateSimulator();

            SeriesResultState a = simulator.SimulateAiOnlySeries(request);
            SeriesResultState b = simulator.SimulateAiOnlySeries(request);

            Assert.That(b.WinnerOrganizationId, Is.EqualTo(a.WinnerOrganizationId));
            Assert.That(b.LoserOrganizationId, Is.EqualTo(a.LoserOrganizationId));
            Assert.That(b.OrganizationAGameWins, Is.EqualTo(a.OrganizationAGameWins));
            Assert.That(b.OrganizationBGameWins, Is.EqualTo(a.OrganizationBGameWins));

            Assert.That(b.GameResults.Count, Is.EqualTo(a.GameResults.Count));
            for (int i = 0; i < a.GameResults.Count; i++)
            {
                Assert.That(b.GameResults[i].GameIndex, Is.EqualTo(a.GameResults[i].GameIndex));
                Assert.That(b.GameResults[i].WinnerOrganizationId, Is.EqualTo(a.GameResults[i].WinnerOrganizationId));
                Assert.That(b.GameResults[i].SimulationSeed, Is.EqualTo(a.GameResults[i].SimulationSeed));
            }
        }

        [Test]
        public void SimulateAiOnlySeries_DoesNotMutateInputCollections()
        {
            var orgAPlayers = new List<PlayerState> { Player("a1"), Player("a2"), Player("a3") };
            var orgBPlayers = new List<PlayerState> { Player("b1"), Player("b2"), Player("b3") };
            var heroes = Enumerable.Range(1, 6)
                .Select(i => new HeroDefinition($"hero_{i}", $"Hero {i}", 100, 10, 2f))
                .ToList();

            var playersById = orgAPlayers.Concat(orgBPlayers).ToDictionary(p => p.Id);
            var heroesById = heroes.ToDictionary(h => h.Id);

            var request = new SeriesSimulationRequest(
                competitionId: "comp_001",
                roundNumber: 1,
                baseSeed: 123,
                organizationAId: "org_a",
                organizationBId: "org_b",
                bestOf: 3,
                organizationAPlayers: orgAPlayers,
                organizationBPlayers: orgBPlayers,
                availableHeroes: heroes,
                playersById: playersById,
                heroesById: heroesById,
                existingOrganizationIds: new HashSet<string> { "org_a", "org_b" },
                existingPlayerIds: new HashSet<string>(playersById.Keys),
                existingHeroIds: new HashSet<string>(heroesById.Keys));

            var playersASnapshot = orgAPlayers.Select(p => p.Id).ToList();
            var playersBSnapshot = orgBPlayers.Select(p => p.Id).ToList();
            var heroesSnapshot = heroes.Select(h => h.Id).ToList();

            _ = CreateSimulator().SimulateAiOnlySeries(request);

            Assert.That(orgAPlayers.Select(p => p.Id).ToList(), Is.EqualTo(playersASnapshot));
            Assert.That(orgBPlayers.Select(p => p.Id).ToList(), Is.EqualTo(playersBSnapshot));
            Assert.That(heroes.Select(h => h.Id).ToList(), Is.EqualTo(heroesSnapshot));
        }

        private static SeriesSimulator CreateSimulator()
        {
            return new SeriesSimulator(
                draftAutoResolver: new DraftAutoResolver(new AiDraftPickService()),
                simulationInputBuilder: new GameSimulationInputBuilder(),
                matchSimulator: new MatchSimulator());
        }

        private static SeriesSimulationRequest CreateRequest(int baseSeed)
        {
            var orgAPlayers = new List<PlayerState> { Player("a1"), Player("a2"), Player("a3") };
            var orgBPlayers = new List<PlayerState> { Player("b1"), Player("b2"), Player("b3") };

            var heroes = Enumerable.Range(1, 6)
                .Select(i => new HeroDefinition($"hero_{i}", $"Hero {i}", 100, 10, 2f))
                .ToList();

            var playersById = orgAPlayers.Concat(orgBPlayers).ToDictionary(p => p.Id);
            var heroesById = heroes.ToDictionary(h => h.Id);

            return new SeriesSimulationRequest(
                competitionId: "comp_001",
                roundNumber: 1,
                baseSeed: baseSeed,
                organizationAId: "org_a",
                organizationBId: "org_b",
                bestOf: 3,
                organizationAPlayers: orgAPlayers,
                organizationBPlayers: orgBPlayers,
                availableHeroes: heroes,
                playersById: playersById,
                heroesById: heroesById,
                existingOrganizationIds: new HashSet<string> { "org_a", "org_b" },
                existingPlayerIds: new HashSet<string>(playersById.Keys),
                existingHeroIds: new HashSet<string>(heroesById.Keys));
        }

        private static PlayerState Player(string id)
        {
            return new PlayerState(
                id,
                "First",
                "Last",
                id,
                "carry",
                skillRating: 50,
                adaptability: 50,
                heroComfort: new PlayerHeroComfortProfile(50, new Dictionary<string, int>()));
        }
    }
}

