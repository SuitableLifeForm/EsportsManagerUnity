using System;
using System.Collections.Generic;
using System.Linq;
using EsportsManager.Domain.Common;

namespace EsportsManager.Domain.Match
{
    public sealed class MatchSimulator
    {
        private const int MaxSteps = 10000;

        public GameSimulationResult SimulateGame(GameSimulationInput input)
        {
            if (input == null) throw new ArgumentNullException(nameof(input));

            if (string.IsNullOrWhiteSpace(input.OrganizationAId) || string.IsNullOrWhiteSpace(input.OrganizationBId))
            {
                throw new ArgumentException("Simulation organization IDs are required.");
            }

            if (string.Equals(input.OrganizationAId, input.OrganizationBId, StringComparison.Ordinal))
            {
                throw new ArgumentException("Simulation must have two different organizations.");
            }

            if (input.Agents == null)
            {
                throw new ArgumentException("Simulation agents are required.");
            }

            var agents = input.Agents
                .Select(a => RuntimeAgentState.FromInput(a))
                .ToList();

            bool hasA = agents.Any(a => a.Alive && string.Equals(a.OrganizationId, input.OrganizationAId, StringComparison.Ordinal));
            bool hasB = agents.Any(a => a.Alive && string.Equals(a.OrganizationId, input.OrganizationBId, StringComparison.Ordinal));
            if (!hasA || !hasB)
            {
                throw new ArgumentException("Simulation must include alive agents for both organizations.");
            }

            var rng = new DeterministicRandom.Rng(input.SimulationSeed);

            float simTime = 0.0f;
            int steps = 0;

            while (TeamHasAlive(input.OrganizationAId, agents)
                   && TeamHasAlive(input.OrganizationBId, agents)
                   && steps < MaxSteps)
            {
                int attackerIndex = GetNextAttackerIndex(agents);
                if (attackerIndex < 0)
                {
                    break;
                }

                RuntimeAgentState attacker = agents[attackerIndex];
                simTime = attacker.NextAttackTime;

                int targetIndex = GetRandomLivingEnemyIndex(attacker.OrganizationId, agents, rng);
                if (targetIndex < 0)
                {
                    break;
                }

                RuntimeAgentState target = agents[targetIndex];
                int newHp = target.CurrentHp - attacker.EffectiveDamage;
                target.CurrentHp = newHp < 0 ? 0 : newHp;

                if (target.CurrentHp <= 0)
                {
                    target.Alive = false;
                }

                attacker.NextAttackTime += attacker.AttackCooldown;

                agents[attackerIndex] = attacker;
                agents[targetIndex] = target;

                steps++;
            }

            if (steps >= MaxSteps)
            {
                throw new InvalidOperationException("Simulation did not end within MaxSteps.");
            }

            string winner = DecideWinner(input.OrganizationAId, input.OrganizationBId, agents);
            return new GameSimulationResult(
                organizationAId: input.OrganizationAId,
                organizationBId: input.OrganizationBId,
                winnerOrganizationId: winner,
                simTime: simTime,
                steps: steps);
        }

        private static bool TeamHasAlive(string organizationId, List<RuntimeAgentState> agents)
        {
            for (int i = 0; i < agents.Count; i++)
            {
                RuntimeAgentState a = agents[i];
                if (a.Alive && string.Equals(a.OrganizationId, organizationId, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static string DecideWinner(string orgA, string orgB, List<RuntimeAgentState> agents)
        {
            bool aAlive = TeamHasAlive(orgA, agents);
            bool bAlive = TeamHasAlive(orgB, agents);

            if (aAlive && !bAlive) return orgA;
            return orgB;
        }

        private static int GetRandomLivingEnemyIndex(
            string attackerOrganizationId,
            List<RuntimeAgentState> agents,
            DeterministicRandom.Rng rng)
        {
            int possibleCount = 0;

            for (int i = 0; i < agents.Count; i++)
            {
                RuntimeAgentState agent = agents[i];
                if (agent.Alive && !string.Equals(agent.OrganizationId, attackerOrganizationId, StringComparison.Ordinal))
                {
                    possibleCount++;
                }
            }

            if (possibleCount == 0)
            {
                return -1;
            }

            int pick = rng.NextIntInclusive(0, possibleCount - 1);
            int seen = 0;
            for (int i = 0; i < agents.Count; i++)
            {
                RuntimeAgentState agent = agents[i];
                if (agent.Alive && !string.Equals(agent.OrganizationId, attackerOrganizationId, StringComparison.Ordinal))
                {
                    if (seen == pick)
                    {
                        return i;
                    }

                    seen++;
                }
            }

            return -1;
        }

        private static int GetNextAttackerIndex(List<RuntimeAgentState> agents)
        {
            int bestIndex = -1;
            float bestTime = float.PositiveInfinity;
            int bestOrder = int.MaxValue;

            for (int i = 0; i < agents.Count; i++)
            {
                RuntimeAgentState agent = agents[i];
                if (!agent.Alive)
                {
                    continue;
                }

                float nextTime = agent.NextAttackTime;
                int order = agent.Order;

                if (nextTime < bestTime)
                {
                    bestIndex = i;
                    bestTime = nextTime;
                    bestOrder = order;
                }
                else if (nextTime == bestTime && order < bestOrder)
                {
                    bestIndex = i;
                    bestOrder = order;
                }
            }

            return bestIndex;
        }

        private struct RuntimeAgentState
        {
            public string OrganizationId;
            public string PlayerId;
            public string HeroId;
            public int MaxHp;
            public int CurrentHp;
            public float AttackCooldown;
            public float NextAttackTime;
            public int EffectiveDamage;
            public bool Alive;
            public int Order;

            public static RuntimeAgentState FromInput(AgentSimulationInput input)
            {
                if (input == null)
                {
                    throw new ArgumentException("Agent input is required.");
                }

                return new RuntimeAgentState
                {
                    OrganizationId = input.OrganizationId,
                    PlayerId = input.PlayerId,
                    HeroId = input.HeroId,
                    MaxHp = input.MaxHp,
                    CurrentHp = input.MaxHp,
                    AttackCooldown = input.AttackCooldown,
                    NextAttackTime = input.AttackCooldown,
                    EffectiveDamage = input.EffectiveDamage,
                    Alive = true,
                    Order = input.Order
                };
            }
        }
    }
}

