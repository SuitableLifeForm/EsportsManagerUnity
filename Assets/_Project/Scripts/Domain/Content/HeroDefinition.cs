namespace EsportsManager.Domain.Content
{
    public sealed class HeroDefinition
    {
        public HeroDefinition(string id, string displayName, int health, int attack, float attackSpeed)
        {
            Id = id;
            DisplayName = displayName;
            Health = health;
            Attack = attack;
            AttackSpeed = attackSpeed;
        }

        public string Id { get; }
        public string DisplayName { get; }
        public int Health { get; }
        public int Attack { get; }
        public float AttackSpeed { get; }
    }
}
