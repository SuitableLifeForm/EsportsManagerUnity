namespace EsportsManager.Domain.Save
{
    public sealed class PlayerHeroAssignmentState
    {
        public PlayerHeroAssignmentState(string organizationId, string playerId, string heroId)
        {
            OrganizationId = organizationId;
            PlayerId = playerId;
            HeroId = heroId;
        }

        public string OrganizationId { get; }
        public string PlayerId { get; }
        public string HeroId { get; }
    }
}

