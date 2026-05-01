namespace EsportsManager.Domain.Match
{
    public sealed class AgentSimulationInput
    {
        public AgentSimulationInput(
            string organizationId,
            string playerId,
            string heroId,
            int maxHp,
            int attack,
            float attackSpeed,
            float attackCooldown,
            int effectiveDamage,
            int order)
        {
            OrganizationId = organizationId;
            PlayerId = playerId;
            HeroId = heroId;
            MaxHp = maxHp;
            Attack = attack;
            AttackSpeed = attackSpeed;
            AttackCooldown = attackCooldown;
            EffectiveDamage = effectiveDamage;
            Order = order;
        }

        public string OrganizationId { get; }
        public string PlayerId { get; }
        public string HeroId { get; }
        public int MaxHp { get; }
        public int Attack { get; }
        public float AttackSpeed { get; }
        public float AttackCooldown { get; }
        public int EffectiveDamage { get; }
        public int Order { get; }
    }
}

