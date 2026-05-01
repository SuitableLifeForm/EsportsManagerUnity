using System;
using System.Collections.Generic;
using System.Linq;

namespace EsportsManager.Domain.Content
{
    public sealed class HeroCatalog
    {
        private readonly Dictionary<string, HeroDefinition> heroesById;

        public HeroCatalog(IEnumerable<HeroDefinition> heroes)
        {
            Heroes = heroes?.ToList() ?? throw new ArgumentNullException(nameof(heroes));
            heroesById = new Dictionary<string, HeroDefinition>(StringComparer.Ordinal);

            foreach (HeroDefinition hero in Heroes)
            {
                if (!string.IsNullOrWhiteSpace(hero.Id) && !heroesById.ContainsKey(hero.Id))
                {
                    heroesById.Add(hero.Id, hero);
                }
            }
        }

        public IReadOnlyList<HeroDefinition> Heroes { get; }
        public IReadOnlyDictionary<string, HeroDefinition> HeroesById => heroesById;
    }
}
