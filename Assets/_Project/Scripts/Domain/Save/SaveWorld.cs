using System;
using System.Collections.Generic;
using System.Linq;
using EsportsManager.Domain.Content;

namespace EsportsManager.Domain.Save
{
    public sealed class SaveWorld
    {
        public SaveWorld(
            CareerState career,
            HeroCatalog heroCatalog,
            IEnumerable<PlayerState> players,
            IEnumerable<OrganizationState> organizations,
            RosterState roster,
            IEnumerable<CompetitionState> competitions)
        {
            Career = career ?? throw new ArgumentNullException(nameof(career));
            HeroCatalog = heroCatalog ?? throw new ArgumentNullException(nameof(heroCatalog));
            Players = players?.ToList() ?? throw new ArgumentNullException(nameof(players));
            Organizations = organizations?.ToList() ?? throw new ArgumentNullException(nameof(organizations));
            Roster = roster ?? throw new ArgumentNullException(nameof(roster));
            Competitions = competitions?.ToList() ?? throw new ArgumentNullException(nameof(competitions));

            PlayersById = FirstValueLookup(Players, player => player.Id);
            OrganizationsById = FirstValueLookup(Organizations, organization => organization.Id);
            CompetitionsById = FirstValueLookup(Competitions, competition => competition.Id);
        }

        public CareerState Career { get; }
        public HeroCatalog HeroCatalog { get; }
        public IReadOnlyList<PlayerState> Players { get; }
        public IReadOnlyList<OrganizationState> Organizations { get; }
        public RosterState Roster { get; }
        public IReadOnlyList<CompetitionState> Competitions { get; }
        public IReadOnlyDictionary<string, PlayerState> PlayersById { get; }
        public IReadOnlyDictionary<string, OrganizationState> OrganizationsById { get; }
        public IReadOnlyDictionary<string, CompetitionState> CompetitionsById { get; }

        private static Dictionary<string, TValue> FirstValueLookup<TValue>(
            IEnumerable<TValue> values,
            Func<TValue, string> getId)
        {
            var lookup = new Dictionary<string, TValue>(StringComparer.Ordinal);

            foreach (TValue value in values)
            {
                string id = getId(value);

                if (!string.IsNullOrWhiteSpace(id) && !lookup.ContainsKey(id))
                {
                    lookup.Add(id, value);
                }
            }

            return lookup;
        }
    }
}
