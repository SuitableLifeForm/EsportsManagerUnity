using System;
using System.Collections.Generic;
using EsportsManager.Domain.Content;
using EsportsManager.Domain.Save;

namespace EsportsManager.Domain.Match
{
    public sealed class GameSimulationInputBuilder
    {
        public GameSimulationInput BuildFromDraftResolution(
            DraftResolution resolution,
            IReadOnlyDictionary<string, PlayerState> playersById,
            IReadOnlyDictionary<string, HeroDefinition> heroesById,
            int simulationSeed)
        {
            if (resolution == null) throw new ArgumentNullException(nameof(resolution));
            if (playersById == null) throw new ArgumentNullException(nameof(playersById));
            if (heroesById == null) throw new ArgumentNullException(nameof(heroesById));

            string orgA = resolution.DraftResult.OrganizationAId;
            string orgB = resolution.DraftResult.OrganizationBId;

            if (!string.Equals(resolution.TeamALineup.OrganizationId, orgA, StringComparison.Ordinal)
                || !string.Equals(resolution.TeamBLineup.OrganizationId, orgB, StringComparison.Ordinal))
            {
                throw new ArgumentException("Lineup organization IDs must match draft result organizations.");
            }

            var agents = new List<AgentSimulationInput>();
            int order = 0;

            BuildAgentsForLineup(agents, resolution.TeamALineup, playersById, heroesById, ref order);
            BuildAgentsForLineup(agents, resolution.TeamBLineup, playersById, heroesById, ref order);

            return new GameSimulationInput(orgA, orgB, agents, simulationSeed);
        }

        private static void BuildAgentsForLineup(
            List<AgentSimulationInput> agents,
            TeamLineupState lineup,
            IReadOnlyDictionary<string, PlayerState> playersById,
            IReadOnlyDictionary<string, HeroDefinition> heroesById,
            ref int order)
        {
            foreach (PlayerHeroAssignmentState assignment in lineup.Assignments)
            {
                if (!playersById.TryGetValue(assignment.PlayerId, out PlayerState player))
                {
                    throw new ArgumentException($"Lineup player '{assignment.PlayerId}' does not exist.");
                }

                if (!heroesById.TryGetValue(assignment.HeroId, out HeroDefinition hero))
                {
                    throw new ArgumentException($"Lineup hero '{assignment.HeroId}' does not exist.");
                }

                int heroComfort = player.HeroComfort.SpecificHeroComfortByHeroId.TryGetValue(hero.Id, out int specific)
                    ? specific
                    : player.HeroComfort.DefaultComfort;

                float affinityRatio = heroComfort / 100.0f;
                float adaptabilityRatio = player.Adaptability / 100.0f;

                float lowComfortPenalty = (1.0f - affinityRatio) * (1.0f - adaptabilityRatio);
                float comfortModifier = 1.0f - (lowComfortPenalty * 0.35f);
                float skillModifier = 0.75f + ((player.SkillRating / 100.0f) * 0.5f);
                float finalModifier = skillModifier * comfortModifier;

                int maxHp = (int)(hero.Health * finalModifier);
                float attackCooldown = 1.0f / hero.AttackSpeed;
                int effectiveDamage = (int)(hero.Attack * finalModifier);

                agents.Add(new AgentSimulationInput(
                    organizationId: lineup.OrganizationId,
                    playerId: player.Id,
                    heroId: hero.Id,
                    maxHp: maxHp,
                    attack: hero.Attack,
                    attackSpeed: hero.AttackSpeed,
                    attackCooldown: attackCooldown,
                    effectiveDamage: effectiveDamage,
                    order: order));

                order++;
            }
        }
    }
}

