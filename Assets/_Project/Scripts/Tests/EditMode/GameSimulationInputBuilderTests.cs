using System;
using System.Collections.Generic;
using System.Linq;
using EsportsManager.Domain.Content;
using EsportsManager.Domain.Match;
using EsportsManager.Domain.Save;
using NUnit.Framework;

namespace EsportsManager.Tests
{
    public sealed class GameSimulationInputBuilderTests
    {
        [Test]
        public void BuildFromDraftResolution_BuildsOneAgentPerLineupAssignmentAndPreservesOrder()
        {
            DraftResolution resolution = CreateResolution(
                teamA: new[] { ("a1", "hero_1"), ("a2", "hero_2"), ("a3", "hero_3") },
                teamB: new[] { ("b1", "hero_4"), ("b2", "hero_5"), ("b3", "hero_6") });

            var playersById = CreatePlayersById();
            var heroesById = CreateHeroesById();

            GameSimulationInput input = new GameSimulationInputBuilder().BuildFromDraftResolution(
                resolution,
                playersById,
                heroesById,
                simulationSeed: 123);

            Assert.That(input.Agents.Count, Is.EqualTo(6));
            Assert.That(input.Agents.Select(a => a.Order).ToList(), Is.EqualTo(new[] { 0, 1, 2, 3, 4, 5 }));
            Assert.That(input.Agents[0].OrganizationId, Is.EqualTo("org_a"));
            Assert.That(input.Agents[3].OrganizationId, Is.EqualTo("org_b"));
        }

        [Test]
        public void BuildFromDraftResolution_UsesSpecificComfortWhenAvailable()
        {
            DraftResolution resolution = CreateResolution(
                teamA: new[] { ("a1", "hero_1"), ("a2", "hero_2"), ("a3", "hero_3") },
                teamB: new[] { ("b1", "hero_4"), ("b2", "hero_5"), ("b3", "hero_6") });

            var playersById = CreatePlayersById(specificComfort: new Dictionary<string, int> { ["hero_1"] = 100 });
            var heroesById = CreateHeroesById(health: 100, attack: 10, attackSpeed: 2f);

            GameSimulationInput input = new GameSimulationInputBuilder().BuildFromDraftResolution(
                resolution,
                playersById,
                heroesById,
                simulationSeed: 1);

            AgentSimulationInput agent = input.Agents[0]; // org_a a1 hero_1

            // With comfort=100 and adaptability=50 and skill=50 (from CreatePlayersById),
            // comfort_modifier = 1.0, skill_modifier = 1.0, final_modifier = 1.0
            Assert.That(agent.MaxHp, Is.EqualTo(100));
            Assert.That(agent.EffectiveDamage, Is.EqualTo(10));
            Assert.That(agent.AttackCooldown, Is.EqualTo(0.5f));
        }

        [Test]
        public void BuildFromDraftResolution_FallsBackToDefaultComfort()
        {
            DraftResolution resolution = CreateResolution(
                teamA: new[] { ("a1", "hero_1"), ("a2", "hero_2"), ("a3", "hero_3") },
                teamB: new[] { ("b1", "hero_4"), ("b2", "hero_5"), ("b3", "hero_6") });

            var playersById = CreatePlayersById(defaultComfort: 0, specificComfort: new Dictionary<string, int>());
            var heroesById = CreateHeroesById(health: 100, attack: 10, attackSpeed: 2f);

            GameSimulationInput input = new GameSimulationInputBuilder().BuildFromDraftResolution(
                resolution,
                playersById,
                heroesById,
                simulationSeed: 1);

            AgentSimulationInput agent = input.Agents[0]; // org_a a1 hero_1

            // comfort=0, affinity_ratio=0, adaptability_ratio=0.5
            // low_penalty=(1-0)*(1-0.5)=0.5
            // comfort_modifier=1-(0.5*0.35)=0.825
            // skill_modifier=1.0, final=0.825
            Assert.That(agent.MaxHp, Is.EqualTo(82));
            Assert.That(agent.EffectiveDamage, Is.EqualTo(8));
        }

        [Test]
        public void BuildFromDraftResolution_RejectsLineupOrganizationMismatch()
        {
            DraftResolution resolution = CreateResolution(
                teamA: new[] { ("a1", "hero_1"), ("a2", "hero_2"), ("a3", "hero_3") },
                teamB: new[] { ("b1", "hero_4"), ("b2", "hero_5"), ("b3", "hero_6") });

            // Tamper lineup org id
            var badLineupA = new TeamLineupState("org_wrong", resolution.TeamALineup.Assignments);
            resolution = new DraftResolution(resolution.DraftResult, badLineupA, resolution.TeamBLineup);

            Assert.That(
                () => new GameSimulationInputBuilder().BuildFromDraftResolution(
                    resolution,
                    CreatePlayersById(),
                    CreateHeroesById(),
                    simulationSeed: 1),
                Throws.TypeOf<ArgumentException>());
        }

        [Test]
        public void BuildFromDraftResolution_RejectsMissingPlayerLookup()
        {
            DraftResolution resolution = CreateResolution(
                teamA: new[] { ("a1", "hero_1"), ("a2", "hero_2"), ("a3", "hero_3") },
                teamB: new[] { ("b1", "hero_4"), ("b2", "hero_5"), ("b3", "hero_6") });

            var playersById = CreatePlayersById();
            playersById.Remove("a1");

            Assert.That(
                () => new GameSimulationInputBuilder().BuildFromDraftResolution(
                    resolution,
                    playersById,
                    CreateHeroesById(),
                    simulationSeed: 1),
                Throws.TypeOf<ArgumentException>());
        }

        [Test]
        public void BuildFromDraftResolution_RejectsMissingHeroLookup()
        {
            DraftResolution resolution = CreateResolution(
                teamA: new[] { ("a1", "hero_1"), ("a2", "hero_2"), ("a3", "hero_3") },
                teamB: new[] { ("b1", "hero_4"), ("b2", "hero_5"), ("b3", "hero_6") });

            var heroesById = CreateHeroesById();
            heroesById.Remove("hero_1");

            Assert.That(
                () => new GameSimulationInputBuilder().BuildFromDraftResolution(
                    resolution,
                    CreatePlayersById(),
                    heroesById,
                    simulationSeed: 1),
                Throws.TypeOf<ArgumentException>());
        }

        private static DraftResolution CreateResolution(
            (string playerId, string heroId)[] teamA,
            (string playerId, string heroId)[] teamB)
        {
            var picks = new List<PlayerHeroAssignmentState>();
            picks.AddRange(teamA.Select(a => new PlayerHeroAssignmentState("org_a", a.playerId, a.heroId)));
            picks.AddRange(teamB.Select(b => new PlayerHeroAssignmentState("org_b", b.playerId, b.heroId)));

            var events = picks.Select(p => new DraftPickEventState(p.OrganizationId, p.PlayerId, p.HeroId)).ToList();

            var draftResult = new DraftResultState("org_a", "org_b", picks, events, draftSeed: 999);

            var teamALineup = new TeamLineupState("org_a", teamA.Select(a => new PlayerHeroAssignmentState("org_a", a.playerId, a.heroId)));
            var teamBLineup = new TeamLineupState("org_b", teamB.Select(b => new PlayerHeroAssignmentState("org_b", b.playerId, b.heroId)));

            return new DraftResolution(draftResult, teamALineup, teamBLineup);
        }

        private static Dictionary<string, PlayerState> CreatePlayersById(int defaultComfort = 50, Dictionary<string, int> specificComfort = null)
        {
            specificComfort ??= new Dictionary<string, int>();
            var comfort = new PlayerHeroComfortProfile(defaultComfort, specificComfort);

            // Keep SkillRating=50 and Adaptability=50 for stable expected math.
            return new[]
                {
                    new PlayerState("a1", "A", "1", "a1", "carry", 50, 50, comfort),
                    new PlayerState("a2", "A", "2", "a2", "carry", 50, 50, comfort),
                    new PlayerState("a3", "A", "3", "a3", "carry", 50, 50, comfort),
                    new PlayerState("b1", "B", "1", "b1", "carry", 50, 50, comfort),
                    new PlayerState("b2", "B", "2", "b2", "carry", 50, 50, comfort),
                    new PlayerState("b3", "B", "3", "b3", "carry", 50, 50, comfort),
                }
                .ToDictionary(p => p.Id);
        }

        private static Dictionary<string, HeroDefinition> CreateHeroesById(int health = 100, int attack = 10, float attackSpeed = 2f)
        {
            return Enumerable.Range(1, 6)
                .Select(i => new HeroDefinition($"hero_{i}", $"Hero {i}", health, attack, attackSpeed))
                .ToDictionary(h => h.Id);
        }
    }
}

