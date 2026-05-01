namespace EsportsManager.Domain.Save
{
    public sealed class PlayerState
    {
        public PlayerState(
            string id,
            string firstName,
            string lastName,
            string handle,
            string primaryRole,
            int skillRating,
            int adaptability,
            PlayerHeroComfortProfile heroComfort)
        {
            Id = id;
            FirstName = firstName;
            LastName = lastName;
            Handle = handle;
            PrimaryRole = primaryRole;
            SkillRating = skillRating;
            Adaptability = adaptability;
            HeroComfort = heroComfort;
        }

        public string Id { get; }
        public string FirstName { get; }
        public string LastName { get; }
        public string Handle { get; }
        public string PrimaryRole { get; }
        public int SkillRating { get; }
        public int Adaptability { get; }
        public PlayerHeroComfortProfile HeroComfort { get; }
    }
}
