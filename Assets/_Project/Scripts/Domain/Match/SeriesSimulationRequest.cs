using System;
using System.Collections.Generic;
using System.Linq;
using EsportsManager.Domain.Content;
using EsportsManager.Domain.Save;

namespace EsportsManager.Domain.Match
{
    public sealed class SeriesSimulationRequest
    {
        public SeriesSimulationRequest(
            string competitionId,
            int roundNumber,
            int baseSeed,
            string organizationAId,
            string organizationBId,
            int bestOf,
            IEnumerable<PlayerState> organizationAPlayers,
            IEnumerable<PlayerState> organizationBPlayers,
            IEnumerable<HeroDefinition> availableHeroes,
            IReadOnlyDictionary<string, PlayerState> playersById,
            IReadOnlyDictionary<string, HeroDefinition> heroesById,
            ISet<string> existingOrganizationIds,
            ISet<string> existingPlayerIds,
            ISet<string> existingHeroIds)
        {
            CompetitionId = competitionId;
            RoundNumber = roundNumber;
            BaseSeed = baseSeed;
            OrganizationAId = organizationAId;
            OrganizationBId = organizationBId;
            BestOf = bestOf;
            OrganizationAPlayers = organizationAPlayers?.ToList() ?? throw new ArgumentNullException(nameof(organizationAPlayers));
            OrganizationBPlayers = organizationBPlayers?.ToList() ?? throw new ArgumentNullException(nameof(organizationBPlayers));
            AvailableHeroes = availableHeroes?.ToList() ?? throw new ArgumentNullException(nameof(availableHeroes));
            PlayersById = playersById ?? throw new ArgumentNullException(nameof(playersById));
            HeroesById = heroesById ?? throw new ArgumentNullException(nameof(heroesById));
            ExistingOrganizationIds = existingOrganizationIds ?? throw new ArgumentNullException(nameof(existingOrganizationIds));
            ExistingPlayerIds = existingPlayerIds ?? throw new ArgumentNullException(nameof(existingPlayerIds));
            ExistingHeroIds = existingHeroIds ?? throw new ArgumentNullException(nameof(existingHeroIds));
        }

        public string CompetitionId { get; }
        public int RoundNumber { get; }
        public int BaseSeed { get; }
        public string OrganizationAId { get; }
        public string OrganizationBId { get; }
        public int BestOf { get; }
        public IReadOnlyList<PlayerState> OrganizationAPlayers { get; }
        public IReadOnlyList<PlayerState> OrganizationBPlayers { get; }
        public IReadOnlyList<HeroDefinition> AvailableHeroes { get; }
        public IReadOnlyDictionary<string, PlayerState> PlayersById { get; }
        public IReadOnlyDictionary<string, HeroDefinition> HeroesById { get; }
        public ISet<string> ExistingOrganizationIds { get; }
        public ISet<string> ExistingPlayerIds { get; }
        public ISet<string> ExistingHeroIds { get; }
    }
}

