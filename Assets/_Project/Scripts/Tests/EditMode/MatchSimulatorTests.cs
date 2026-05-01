using System.Collections.Generic;
using System.Linq;
using EsportsManager.Domain.Match;
using NUnit.Framework;

namespace EsportsManager.Tests
{
    public sealed class MatchSimulatorTests
    {
        [Test]
        public void SimulateGame_IsDeterministicForSameSeedAndInput()
        {
            GameSimulationInput input = CreateInput(seed: 123, aDamage: 10, bDamage: 10);

            GameSimulationResult r1 = new MatchSimulator().SimulateGame(input);
            GameSimulationResult r2 = new MatchSimulator().SimulateGame(input);

            Assert.That(r1.WinnerOrganizationId, Is.EqualTo(r2.WinnerOrganizationId));
            Assert.That(r1.Steps, Is.EqualTo(r2.Steps));
            Assert.That(r1.SimTime, Is.EqualTo(r2.SimTime));
        }

        [Test]
        public void SimulateGame_StrongerTeamWinsDeterministically()
        {
            // Team A one-shots, Team B does not.
            GameSimulationInput input = CreateInput(seed: 1, aDamage: 1000, bDamage: 1);

            GameSimulationResult result = new MatchSimulator().SimulateGame(input);
            Assert.That(result.WinnerOrganizationId, Is.EqualTo("org_a"));
        }

        [Test]
        public void SimulateGame_DoesNotMutateInput()
        {
            GameSimulationInput input = CreateInput(seed: 123, aDamage: 10, bDamage: 10);

            // Snapshot inputs
            var snapshot = input.Agents
                .Select(a => (a.OrganizationId, a.PlayerId, a.HeroId, a.MaxHp, a.AttackCooldown, a.EffectiveDamage, a.Order))
                .ToList();

            _ = new MatchSimulator().SimulateGame(input);

            var after = input.Agents
                .Select(a => (a.OrganizationId, a.PlayerId, a.HeroId, a.MaxHp, a.AttackCooldown, a.EffectiveDamage, a.Order))
                .ToList();

            Assert.That(after, Is.EqualTo(snapshot));
        }

        [Test]
        public void SimulateGame_ReturnsWinnerThatIsOneOfTheTwoOrganizations()
        {
            GameSimulationInput input = CreateInput(seed: 123, aDamage: 10, bDamage: 10);
            GameSimulationResult result = new MatchSimulator().SimulateGame(input);

            Assert.That(result.WinnerOrganizationId == "org_a" || result.WinnerOrganizationId == "org_b", Is.True);
        }

        private static GameSimulationInput CreateInput(int seed, int aDamage, int bDamage)
        {
            // Two agents per team so target selection matters, but tests stay deterministic.
            var agents = new List<AgentSimulationInput>
            {
                new AgentSimulationInput("org_a", "a1", "h1", maxHp: 100, attack: 1, attackSpeed: 1f, attackCooldown: 1f, effectiveDamage: aDamage, order: 0),
                new AgentSimulationInput("org_a", "a2", "h2", maxHp: 100, attack: 1, attackSpeed: 1f, attackCooldown: 1f, effectiveDamage: aDamage, order: 1),
                new AgentSimulationInput("org_b", "b1", "h3", maxHp: 100, attack: 1, attackSpeed: 1f, attackCooldown: 1f, effectiveDamage: bDamage, order: 2),
                new AgentSimulationInput("org_b", "b2", "h4", maxHp: 100, attack: 1, attackSpeed: 1f, attackCooldown: 1f, effectiveDamage: bDamage, order: 3),
            };

            return new GameSimulationInput("org_a", "org_b", agents, simulationSeed: seed);
        }
    }
}

