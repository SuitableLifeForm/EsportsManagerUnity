using System;
using System.Collections.Generic;
using System.Linq;
using EsportsManager.Domain.Common;
using EsportsManager.Domain.Content;
using EsportsManager.Domain.Save;

namespace EsportsManager.Domain.Generation
{
    public sealed class PlayerHeroComfortGenerator
    {
        private const int MaxSpecificHeroCount = 4;
        private const int MinDefaultComfort = 35;
        private const int MaxDefaultComfort = 55;
        private const int MinSpecificComfort = 65;
        private const int MaxSpecificComfort = 95;
        private const string SeedLabel = "player_hero_comfort_generator";

        public IReadOnlyList<PlayerState> Apply(NewCareerConfig config, IEnumerable<PlayerState> players, IEnumerable<HeroDefinition> heroes)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            if (players == null)
            {
                throw new ArgumentNullException(nameof(players));
            }

            if (heroes == null)
            {
                throw new ArgumentNullException(nameof(heroes));
            }

            // Game invariant for this generator pass.
            // We keep the implementation simple and fail fast if the beta authored hero set is too small.
            var heroIds = heroes
                .Select(h => h.Id)
                .OrderBy(id => id, StringComparer.Ordinal)
                .ToList();

            if (heroIds.Count < MaxSpecificHeroCount)
            {
                throw new InvalidOperationException(
                    $"Expected at least {MaxSpecificHeroCount} heroes for comfort generation, but found {heroIds.Count}.");
            }

            int seed = DeterministicRandom.DeriveSeed(config.Seed, SeedLabel);
            var rng = new DeterministicRandom.Rng(seed);

            var output = new List<PlayerState>();

            foreach (PlayerState player in players.OrderBy(p => p.Id, StringComparer.Ordinal))
            {
                // Preserve Godot RNG call order:
                // 1) heroNum
                // 2) shuffle hero IDs
                // 3) default comfort
                // 4) specific comfort values
                int heroNum = rng.NextIntInclusive(0, MaxSpecificHeroCount);

                var shuffledHeroIds = heroIds.ToList();
                DeterministicRandom.ShuffleInPlace(shuffledHeroIds, rng);

                int defaultComfort = rng.NextIntInclusive(MinDefaultComfort, MaxDefaultComfort);

                var specific = new Dictionary<string, int>(StringComparer.Ordinal);
                for (int i = 0; i < heroNum; i++)
                {
                    string heroId = shuffledHeroIds[i];
                    specific[heroId] = rng.NextIntInclusive(MinSpecificComfort, MaxSpecificComfort);
                }

                var profile = new PlayerHeroComfortProfile(defaultComfort, specific);
                output.Add(new PlayerState(
                    player.Id,
                    player.FirstName,
                    player.LastName,
                    player.Handle,
                    player.PrimaryRole,
                    player.SkillRating,
                    player.Adaptability,
                    profile));
            }

            return output;
        }
    }
}

