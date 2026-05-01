using System.Collections.Generic;
using EsportsManager.Domain.Content;
using EsportsManager.Domain.Save;

namespace EsportsManager.Infrastructure.ContentLoading
{
    public sealed class PrototypeContentSet
    {
        public PrototypeContentSet(
            IReadOnlyList<HeroDefinition> heroes,
            IReadOnlyList<PlayerState> players,
            IReadOnlyList<OrganizationState> organizations)
        {
            Heroes = heroes;
            Players = players;
            Organizations = organizations;
        }

        public IReadOnlyList<HeroDefinition> Heroes { get; }
        public IReadOnlyList<PlayerState> Players { get; }
        public IReadOnlyList<OrganizationState> Organizations { get; }
    }
}
